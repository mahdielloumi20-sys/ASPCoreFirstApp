using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalController(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    // GET: /Rental/Create?movieId=1
    public async Task<IActionResult> Create(int movieId)
    {
        var movie = await _catalog.Movies.AsNoTracking()
                                         .FirstOrDefaultAsync(m => m.Id == movieId);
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
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return NotFound();

        if (!movie.IsAvailable)
        {
            ModelState.AddModelError(string.Empty, "Ce film est déjà loué.");
            await LoadCustomersAsync(customerId);
            return View(movie);
        }

        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
        {
            ModelState.AddModelError(string.Empty, "Client inconnu.");
            await LoadCustomersAsync();
            return View(movie);
        }

        _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId });
        await _rental.SaveChangesAsync();      // transaction 1 : base de location

        movie.IsAvailable = false;
        await _catalog.SaveChangesAsync();     // transaction 2 : base du catalogue

        return RedirectToAction("Index", "Movie");
    }

    private async Task LoadCustomersAsync(int? selectedId = null)
    {
        var customers = await _rental.Customers.AsNoTracking()
                                               .OrderBy(c => c.Name)
                                               .ToListAsync();
        ViewBag.Customers = new SelectList(customers, "Id", "Name", selectedId);
    }
}