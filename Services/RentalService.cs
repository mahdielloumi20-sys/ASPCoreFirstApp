using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Repositories;


namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly IGenericRepository<Rental> _rentalRepo;
    private readonly IGenericRepository<Customer> _customerRepo;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental,
                         IGenericRepository<Rental> rentalRepo,
                         IGenericRepository<Customer> customerRepo)
    {
        _catalog = catalog;
        _rental = rental;
        _rentalRepo = rentalRepo;
        _customerRepo = customerRepo;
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
}