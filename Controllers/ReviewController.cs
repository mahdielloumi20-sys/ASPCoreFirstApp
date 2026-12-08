using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace ASPCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly ApplicationDbContext _catalog;
    private readonly IMongoCollection<Review> _reviews;

    public ReviewController(ApplicationDbContext catalog, IMongoDatabase mongo)
    {
        _catalog = catalog;
        _reviews = mongo.GetCollection<Review>("reviews");
    }

    // GET: /Review?movieId=1
    public async Task<IActionResult> Index(int movieId)
    {
        var movie = await _catalog.Movies.AsNoTracking()
                                         .FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return NotFound();

        var reviews = await _reviews.Find(r => r.MovieId == movieId)
                                    .SortByDescending(r => r.CreatedAt)
                                    .ToListAsync();

        return View(new MovieReviewsViewModel { Movie = movie, Reviews = reviews });
    }

    // POST: /Review/Create?movieId=1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int movieId, int rating, string? comment, string? tags)
    {
        if (!await _catalog.Movies.AnyAsync(m => m.Id == movieId))
            return NotFound();

        if (rating < 1 || rating > 5)
        {
            TempData["Error"] = "La note doit être comprise entre 1 et 5.";
            return RedirectToAction(nameof(Index), new { movieId });
        }

        var review = new Review
        {
            MovieId = movieId,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = (tags ?? "")
                   .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .ToList()
        };

        await _reviews.InsertOneAsync(review);
        return RedirectToAction(nameof(Index), new { movieId });
    }
}