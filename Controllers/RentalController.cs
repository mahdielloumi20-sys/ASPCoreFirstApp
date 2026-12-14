using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace ASPCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IMovieService _movies;
    private readonly ICustomerService _customers;
    private readonly IRentalService _rentals;

    public RentalController(IMovieService movies, ICustomerService customers, IRentalService rentals)
    {
        _movies = movies;
        _customers = customers;
        _rentals = rentals;
    }

    // GET: /Rental/Create?movieId=1
    public async Task<IActionResult> Create(int movieId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null)
            return NotFound();

        await LoadCustomersAsync();
        return View(movie);
    }

    // POST: /Rental/Create?movieId=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int customerId)
    {
        var movie = await _movies.GetByIdAsync(movieId);
        if (movie is null)
            return NotFound();

        var result = await _rentals.RentAsync(movieId, customerId);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "La location a échoué.");
            await LoadCustomersAsync(customerId);
            return View(movie);
        }

        return RedirectToAction("Index", "Movie");
    }

    private async Task LoadCustomersAsync(int? selectedId = null)
    {
        var customers = await _customers.GetAllAsync();
        ViewBag.Customers = new SelectList(customers, "Id", "Name", selectedId);
    }
}