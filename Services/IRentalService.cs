using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);

    // 9. Les n dernières locations d'un client
    Task<IReadOnlyList<Rental>> GetLastRentalsAsync(int customerId, int n);

    // 12. Nombre moyen de locations par client (tous les clients comptent)
    Task<double> GetAverageRentalsPerCustomerAsync();
}