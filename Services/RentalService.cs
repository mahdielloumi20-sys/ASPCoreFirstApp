using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
            private readonly IGenericRepository<Rental> _rentalRepo;
    private readonly IGenericRepository<Customer> _customerRepo;
    private readonly IMovieRepository _movieRepo;
    private readonly IUnitOfWork _uow;
    private readonly IAccountService _accounts;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IGenericRepository<Rental> rentalRepo,
                         IGenericRepository<Customer> customerRepo,
                         IMovieRepository movieRepo,
                         IUnitOfWork uow,
                         IAccountService accounts,
                         ILogger<RentalService> logger)
    {
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
        _movieRepo = movieRepo;
        _uow = uow;
        _accounts = accounts;
        _logger = logger;
    }
        public async Task<RentalResult> RentAsync(int movieId, string userId)
    {
        var movie = await _movieRepo.GetByIdAsync(movieId);
        if (movie is null)
            return RentalResult.Fail("Film introuvable.");

        if (!movie.IsAvailable)
            return RentalResult.Fail("Ce film est déjà loué.");

        int customerId;
        try
        {
            customerId = await _accounts.EnsureCustomerAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Location : client introuvable ou non créable pour l'utilisateur {UserId}.", userId);
            return RentalResult.Fail("Votre compte client est indisponible, veuillez réessayer plus tard.");
        }

        movie.IsAvailable = false;
        try
        {
            await _uow.SaveCatalogAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Location du film {MovieId} : conflit de concurrence (déjà loué).", movieId);
            return RentalResult.Fail("Ce film vient d'être loué par un autre client.");
        }

        try
        {
            await _rentalRepo.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId });
            await _uow.SaveRentalAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Location du film {MovieId} : échec de l'écriture, compensation.", movieId);

            // Compensation : remettre le film à disposition
            movie.IsAvailable = true;
            await _uow.SaveCatalogAsync();
            return RentalResult.Fail("La location a échoué : le film a été remis à disposition.");
        }

        return RentalResult.Ok();
    }
    public async Task<IReadOnlyList<Rental>> GetLastRentalsAsync(int customerId, int n)
    {
        n = Math.Clamp(n, 1, 100);

        var query = _rentalRepo.Query()
                               .Where(r => r.CustomerId == customerId)
                               .OrderByDescending(r => r.RentedAt)
                               .ThenByDescending(r => r.Id)
                               .Take(n);

        Console.WriteLine("=== SQL (n°9, dernières locations) ===");
        Console.WriteLine(query.ToQueryString());

        return await query.ToListAsync();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var query = _customerRepo.Query()
                                 .Select(c => (double?)c.Rentals.Count());

        Console.WriteLine("=== SQL (n°12, moyenne par client) ===");
        Console.WriteLine(query.ToQueryString());

        return await query.AverageAsync() ?? 0;
    }

    public async Task<IReadOnlyList<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top)
    {
        top = Math.Clamp(top, 1, 50);

        var countsQuery = _rentalRepo.Query()
                                     .GroupBy(r => r.MovieId)
                                     .Select(g => new { MovieId = g.Key, Count = g.Count() })
                                     .OrderByDescending(x => x.Count)
                                     .ThenBy(x => x.MovieId)
                                     .Take(top);

        Console.WriteLine("=== SQL n°10 - requête 1 (CinemaRentalDb) ===");
        Console.WriteLine(countsQuery.ToQueryString());

        var counts = await countsQuery.ToListAsync();
        if (counts.Count == 0)
            return [];

        // UNE seule requête pour tous les titres (pas de boucle : pas de N+1)
        var ids = counts.Select(c => c.MovieId).ToList();

        var titlesQuery = _movieRepo.Query()
                                    .Where(m => ids.Contains(m.Id))
                                    .Select(m => new { m.Id, m.Name });

        Console.WriteLine("=== SQL n°10 - requête 2 (CinemaDb) ===");
        Console.WriteLine(titlesQuery.ToQueryString());

        var titles = await titlesQuery.ToDictionaryAsync(m => m.Id, m => m.Name);

        // Assemblage en mémoire ; une location peut référencer un film supprimé (pas de clé étrangère inter-bases)
        return counts.Select(c => new MovieRentalCountVm
        {
            MovieId = c.MovieId,
            Title = titles.GetValueOrDefault(c.MovieId, "(film supprimé)"),
            RentalCount = c.Count
        }).ToList();
    }

    public async Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedQuery = _rentalRepo.Query().Select(r => r.MovieId).Distinct();

        Console.WriteLine("=== SQL n°11 - requête 1 (CinemaRentalDb) ===");
        Console.WriteLine(rentedQuery.ToQueryString());

        var rentedIds = await rentedQuery.ToListAsync();

        var neverQuery = _movieRepo.Query()
                                   .Where(m => !rentedIds.Contains(m.Id))
                                   .OrderBy(m => m.Name)
                                   .Select(m => new MovieListItemVm
                                   {
                                       Name = m.Name,
                                       GenreName = m.Genre!.Name,
                                       IsAvailable = m.IsAvailable
                                   });

        Console.WriteLine("=== SQL n°11 - requête 2 (CinemaDb) ===");
        Console.WriteLine(neverQuery.ToQueryString());

        return await neverQuery.ToListAsync();
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        // Requête 1 (CinemaRentalDb)
        var rentals = await _rentalRepo.Query()
                                       .Where(r => r.CustomerId == customerId)
                                       .OrderByDescending(r => r.RentedAt)
                                       .ThenByDescending(r => r.Id)
                                       .Select(r => new { r.Id, r.MovieId, r.RentedAt })
                                       .ToListAsync();
        if (rentals.Count == 0)
            return [];

        // Requête 2 (CinemaDb) : tous les titres d'un coup (IN), sans boucle
        var ids = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movieRepo.Query()
                                     .Where(m => ids.Contains(m.Id))
                                     .Select(m => new { m.Id, m.Name })
                                     .ToDictionaryAsync(m => m.Id, m => m.Name);

        // Assemblage en mémoire
        return rentals.Select(r => new RentalHistoryItemVm
        {
            RentalId = r.Id,
            MovieId = r.MovieId,
            MovieTitle = titles.GetValueOrDefault(r.MovieId, "(film supprimé)"),
            RentedAt = r.RentedAt
        }).ToList();
    }

    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryNPlusOneAsync(int customerId)
    {
        var rentals = await _rentalRepo.Query()
                                       .Where(r => r.CustomerId == customerId)
                                       .OrderByDescending(r => r.RentedAt)
                                       .ToListAsync();

        var result = new List<RentalHistoryItemVm>();
        foreach (var r in rentals)
        {
            var movie = await _movieRepo.GetByIdAsync(r.MovieId);   // un SELECT par location
            result.Add(new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieTitle = movie?.Name ?? "(film supprimé)",
                RentedAt = r.RentedAt
            });
        }
        return result;
    }
    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetMyRentalsAsync(string userId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        if (customerId is null)
            return [];

        return await GetRentalHistoryAsync(customerId.Value);
    }
    public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, string userId)
    {
        var customerId = await _accounts.GetCustomerIdAsync(userId);
        if (customerId is null)
            return null;   

        var ownerId = customerId.Value;
        var rental = await _rentalRepo.Query()
                                      .Include(r => r.Customer)
                                      .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == ownerId);
        if (rental is null)
            return null;

        var title = await _movieRepo.Query()
                                    .Where(m => m.Id == rental.MovieId)
                                    .Select(m => m.Name)
                                    .FirstOrDefaultAsync();

        return new RentalDetailsVm
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieTitle = title ?? "(film supprimé)",
            CustomerName = rental.Customer?.Name ?? "",
            CustomerEmail = rental.Customer?.Email,
            RentedAt = rental.RentedAt
        };
    }
}