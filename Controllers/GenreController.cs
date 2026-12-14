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
    // GET: /Genre/Edit/<guid>
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null)
            return NotFound();

        return View(genre);
    }

    // POST: /Genre/Edit/<guid>
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Name")] Genre genre)
    {
        genre.Id = id;

        if (!ModelState.IsValid)
            return View(genre);

        if (!await _genres.UpdateAsync(id, genre.Name))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    // GET: /Genre/Delete/<guid>
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null)
            return NotFound();

        ViewBag.CanDelete = await _genres.CanDeleteAsync(id);
        return View(genre);
    }

    // POST: /Genre/DeleteConfirmed/<guid>
    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        var result = await _genres.DeleteAsync(id);

        if (result.IsNotFound)
            return NotFound();

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Delete), new { id });
        }

        TempData["Success"] = "Genre supprimé.";
        return RedirectToAction(nameof(Index));
    }
}