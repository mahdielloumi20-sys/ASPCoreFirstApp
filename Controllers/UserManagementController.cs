using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UserManagementController : Controller
{
    private readonly IAccountService _accounts;

    public UserManagementController(IAccountService accounts) => _accounts = accounts;

    // GET: /UserManagement
    public async Task<IActionResult> Index()
        => View(await _accounts.GetUsersAsync());
}