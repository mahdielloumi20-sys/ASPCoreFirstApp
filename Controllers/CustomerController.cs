using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace ASPCoreFirstApp.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;

    public CustomerController(ICustomerService customers) => _customers = customers;

    // GET: /Customer  (méthode 1 : Include)
    public async Task<IActionResult> Index()
        => View(await _customers.GetAllWithMembershipAsync());

    // GET: /Customer/IndexLight  (méthode 2 : Select vers ViewModel)
    public async Task<IActionResult> IndexLight()
        => View(await _customers.GetListAsync());

    // GET: /Customer/Create
    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    // POST: /Customer/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (!ModelState.IsValid)
        {
            await LoadMembershipsAsync();

            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            return View(c);
        }

        await _customers.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        var types = await _customers.GetMembershipTypesAsync();
        ViewBag.Memberships = types
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}