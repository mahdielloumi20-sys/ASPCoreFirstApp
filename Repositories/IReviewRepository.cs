using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Repositories;

public interface IReviewRepository
{
    Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId);
    Task InsertAsync(Review review);          
    Task<double?> GetAverageRatingAsync(int movieId);
}