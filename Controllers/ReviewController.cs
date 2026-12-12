using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly IReviewService _reviews;

    public ReviewController(IReviewService reviews) => _reviews = reviews;

    // GET: /Review?movieId=1
    public async Task<IActionResult> Index(int movieId)
    {
        var vm = await _reviews.GetMovieReviewsAsync(movieId);
        if (vm is null)
            return NotFound();

        return View(vm);
    }

    // POST: /Review/Create?movieId=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int rating, string? comment, string? tags)
    {
        var result = await _reviews.AddAsync(movieId, rating, comment, tags);

        if (result.IsNotFound)
            return NotFound();

        if (!result.Success)
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { movieId });
    }
}