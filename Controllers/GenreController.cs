using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace ASPCoreFirstApp.Controllers;

public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;
    [AllowAnonymous]
    public async Task<IActionResult> Index()
        => View(await _genres.GetAllAsync());
    
    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult Create() => View();

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genres.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }
}