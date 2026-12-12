using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public record ReviewSummary(IReadOnlyList<Review> Reviews, double? AverageRating);