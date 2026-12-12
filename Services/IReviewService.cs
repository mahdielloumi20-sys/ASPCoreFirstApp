using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public interface IReviewService
{
    Task<MovieReviewsViewModel?> GetMovieReviewsAsync(int movieId);

    Task<ServiceResult> AddAsync(int movieId, int rating, string? comment, string? tags);
    Task<ReviewSummary> GetSummaryAsync(int movieId);
}