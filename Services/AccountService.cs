using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;
using ASPCoreFirstApp.Models.VM;
using Microsoft.EntityFrameworkCore;


namespace ASPCoreFirstApp.Services;

public class AccountService : IAccountService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ICustomerService _customers;
    private readonly ILogger<AccountService> _logger;

    public AccountService(UserManager<ApplicationUser> users, ICustomerService customers,
                          ILogger<AccountService> logger)
    {
        _users = users;
        _customers = customers;
        _logger = logger;
    }

    public async Task<IdentityResult> RegisterAsync(ApplicationUser user, string password)
    {
        var result = await _users.CreateAsync(user, password);
        if (!result.Succeeded)
            return result;

        Customer? customer = null;
        try
        {
            var roleResult = await _users.AddToRoleAsync(user, AppRoles.Customer);
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Attribution du rôle impossible : "
                    + string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            customer = await _customers.CreateForUserAsync(user.Email ?? user.UserName!, user.Email);
            user.CustomerId = customer.Id;
            var update = await _users.UpdateAsync(user);
            if (!update.Succeeded)
                throw new InvalidOperationException("Liaison compte/client impossible : "
                    + string.Join("; ", update.Errors.Select(e => e.Description)));

            return IdentityResult.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Inscription de {Email} : échec après la création du compte, compensation.", user.Email);
            await CompensateAsync(user, customer);

            return IdentityResult.Failed(new IdentityError
            {
                Code = "RegistrationFailed",
                Description = "L'inscription n'a pas pu être finalisée. Aucun compte n'a été créé, veuillez réessayer plus tard."
            });
        }
    }

    private async Task CompensateAsync(ApplicationUser user, Customer? customer)
    {
        if (customer is not null)
        {
            try { await _customers.DeleteAsync(customer.Id); }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Compensation : client {CustomerId} non supprimé (orphelin).", customer.Id);
            }
        }

        try { await _users.DeleteAsync(user); }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Compensation : compte {Email} non supprimé (compte sans client à réparer).", user.Email);
        }
    }

    public async Task<int> EnsureCustomerAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Utilisateur introuvable.");

        if (user.CustomerId is int existing && await _customers.ExistsAsync(existing))
            return existing;

        var customer = await _customers.CreateForUserAsync(user.Email ?? user.UserName!, user.Email);

        user.CustomerId = customer.Id;
        var update = await _users.UpdateAsync(user);
        if (!update.Succeeded)
        {
            await _customers.DeleteAsync(customer.Id);  
            throw new InvalidOperationException("Impossible de relier le compte à son client.");
        }

        return customer.Id;
    }
    public async Task<IReadOnlyList<UserListItemVm>> GetUsersAsync()
        => await _users.Users
                       .AsNoTracking()
                       .OrderBy(u => u.Email)
                       .Select(u => new UserListItemVm { Email = u.Email ?? "", City = u.City })
                       .ToListAsync();
    public async Task<int?> GetCustomerIdAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        return user?.CustomerId;
    }
}