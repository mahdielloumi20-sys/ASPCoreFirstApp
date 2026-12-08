using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Models;

public class PaginatedList<T> : List<T>
{
    public int PageIndex { get; }
    public int PageSize { get; }
    public int TotalCount { get; }
    public int TotalPages { get; }

    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;

    private PaginatedList(List<T> items, int totalCount, int pageIndex, int pageSize)
    {
        PageIndex = pageIndex;
        PageSize = pageSize;
        TotalCount = totalCount;
        TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        AddRange(items);
    }

    public static async Task<PaginatedList<T>> CreateAsync(
        IQueryable<T> source, int pageIndex, int pageSize)
    {
        var count = await source.CountAsync();

        var totalPages = (int)Math.Ceiling(count / (double)pageSize);
        pageIndex = Math.Clamp(pageIndex, 1, Math.Max(1, totalPages));

        var items = await source.Skip((pageIndex - 1) * pageSize)
                                .Take(pageSize)
                                .ToListAsync();

        return new PaginatedList<T>(items, count, pageIndex, pageSize);
    }
}