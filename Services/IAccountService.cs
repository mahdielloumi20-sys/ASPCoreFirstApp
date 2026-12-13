using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace ASPCoreFirstApp.Services;

public interface IAccountService
{
    Task<IdentityResult> RegisterAsync(ApplicationUser user, string password);
    Task<int> EnsureCustomerAsync(string userId);
}