using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public interface IAccountService
{
    Task<IdentityResult> RegisterAsync(ApplicationUser user, string password);
    Task<int> EnsureCustomerAsync(string userId);
    Task<IReadOnlyList<UserListItemVm>> GetUsersAsync();
    Task<int?> GetCustomerIdAsync(string userId);    
}