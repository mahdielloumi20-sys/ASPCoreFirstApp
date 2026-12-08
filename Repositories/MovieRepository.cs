using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId)
        => await _set.AsNoTracking()
                     .Include(m => m.Genre)
                     .Where(m => m.GenreId == genreId)
                     .ToListAsync();

    public async Task<IEnumerable<Movie>> GetAvailableAsync()
        => await _set.AsNoTracking()
                     .Include(m => m.Genre)
                     .Where(m => m.IsAvailable)
                     .ToListAsync();
}