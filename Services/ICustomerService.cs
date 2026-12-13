using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public interface ICustomerService
{
    // Méthode 1 : entités complètes avec leur abonnement (Include)
    Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync();

    // Méthode 2 : projection vers un ViewModel (colonnes utiles seulement)
    Task<IReadOnlyList<CustomerListItemVm>> GetListAsync();

    Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync();

    Task CreateAsync(Customer customer);
    Task<IReadOnlyList<Customer>> GetAllAsync();
    Task<Customer> CreateForUserAsync(string name, string? email);
    Task<bool> ExistsAsync(int id);
    Task DeleteAsync(int id);    
}