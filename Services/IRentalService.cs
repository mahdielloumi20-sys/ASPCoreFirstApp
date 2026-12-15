using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, string userId);
    Task<IReadOnlyList<RentalHistoryItemVm>> GetMyRentalsAsync(string userId);

    // 9. Les n dernières locations d'un client
    Task<IReadOnlyList<Rental>> GetLastRentalsAsync(int customerId, int n);

    // 12. Nombre moyen de locations par client (tous les clients comptent)
    Task<double> GetAverageRentalsPerCustomerAsync();

    // 10. Les films les plus loués, avec leur titre (deux bases)
    Task<IReadOnlyList<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);

    // 11. Les films du catalogue jamais loués (deux bases)
    Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync();
    
    // I.6 : historique d'un client, titre (catalogue) + date (location) : deux requêtes
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    // Démonstration pédagogique du N+1 
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryNPlusOneAsync(int customerId);
    // Q11 : la location n'est renvoyée que si elle appartient à l'utilisateur
    Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, string userId);
}