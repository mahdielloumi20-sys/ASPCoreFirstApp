using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Repositories;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
        private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly IGenericRepository<Rental> _rentalRepo;
    private readonly IGenericRepository<Customer> _customerRepo;
    private readonly IMovieRepository _movieRepo;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental,
                         IGenericRepository<Rental> rentalRepo,
                         IGenericRepository<Customer> customerRepo,
                         IMovieRepository movieRepo)
    {
        _catalog = catalog;
        _rental = rental;
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
        _movieRepo = movieRepo;
    }
    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        // Le film est chargé AVEC suivi (pas d'AsNoTracking) : on va le modifier.
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return RentalResult.Fail("Film introuvable.");

        if (!movie.IsAvailable)
            return RentalResult.Fail("Ce film est déjà loué.");

        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return RentalResult.Fail("Client introuvable.");

        // Écriture 1 (base du catalogue) : réserver le film.
        movie.IsAvailable = false;
        await _catalog.SaveChangesAsync();

        try
        {
            // Écriture 2 (base de location) : créer la location.
            _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId });
            await _rental.SaveChangesAsync();
        }
        catch (Exception)
        {
            // Compensation : annuler l'écriture 1.
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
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
}