using ASPCoreFirstApp.Models;
using MongoDB.Driver;

namespace ASPCoreFirstApp.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoDatabase database)
        => _reviews = database.GetCollection<Review>("reviews");

    public async Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId)
        => await _reviews.Find(r => r.MovieId == movieId)
                         .SortByDescending(r => r.CreatedAt)
                         .ToListAsync();

    public Task InsertAsync(Review review)
        => _reviews.InsertOneAsync(review);

    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var stats = await _reviews.Aggregate()
                                  .Match(r => r.MovieId == movieId)
                                  .Group(r => r.MovieId, g => new { Avg = g.Average(r => r.Rating) })
                                  .FirstOrDefaultAsync();
        return stats?.Avg;
    }
}