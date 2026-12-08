using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<IEnumerable<Movie>> GetByGenreAsync(Guid genreId);
    Task<IEnumerable<Movie>> GetAvailableAsync();
}