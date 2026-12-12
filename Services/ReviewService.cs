using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;   
    private readonly IMovieRepository _movies;    

    public ReviewService(IReviewRepository reviews, IMovieRepository movies)
    {
        _reviews = reviews;
        _movies = movies;
    }

    public async Task<MovieReviewsViewModel?> GetMovieReviewsAsync(int movieId)
    {
        var movie = await _movies.Query().FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return null;

        var reviews = await _reviews.GetByMovieAsync(movieId);
        return new MovieReviewsViewModel { Movie = movie, Reviews = reviews.ToList() };
    }

    public async Task<ServiceResult> AddAsync(int movieId, int rating, string? comment, string? tags)
    {
        if (!await _movies.Query().AnyAsync(m => m.Id == movieId))
            return ServiceResult.NotFound();

        if (rating < 1 || rating > 5)
            return ServiceResult.Fail("La note doit être comprise entre 1 et 5.");

        var review = new Review
        {
            MovieId = movieId,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            Tags = (tags ?? "")
                   .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                   .ToList()
        };

        await _reviews.InsertAsync(review);
        return ServiceResult.Ok();
    }
    public async Task<ReviewSummary> GetSummaryAsync(int movieId)
    {
        var reviews = await _reviews.GetByMovieAsync(movieId);
        var average = await _reviews.GetAverageRatingAsync(movieId);
        return new ReviewSummary(reviews, average);
    }
}