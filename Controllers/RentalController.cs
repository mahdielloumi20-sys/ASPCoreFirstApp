using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _userManager = userManager;
    }

    // GET: /Rental/MesLocations
    public async Task<IActionResult> MesLocations()
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        return View(await _rentals.GetMyRentalsAsync(userId));
    }

    // POST: /Rental/Louer/5
    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        // L'identité vient de la session (cookie), jamais du formulaire
        var userId = _userManager.GetUserId(User);
        if (userId is null)
            return Challenge();

        var result = await _rentals.RentAsync(movieId, userId);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["Success"] = "Film loué avec succès.";
        return RedirectToAction(nameof(MesLocations));
    }
}