using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class RentalService : IRentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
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
}