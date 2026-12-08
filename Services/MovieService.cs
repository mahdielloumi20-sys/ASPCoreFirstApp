using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;

    public MovieService(IMovieRepository movies) => _movies = movies;

    public async Task<IReadOnlyList<Movie>> GetByGenreNameAsync(string genreName)
        => await _movies.Query()
                        .Include(m => m.Genre)
                        .Where(m => m.Genre!.Name == genreName)
                        .OrderBy(m => m.Name)
                        .ToListAsync();

    public async Task<IReadOnlyList<Movie>> GetAllOrderedAsync()
        => await _movies.Query()
                        .Include(m => m.Genre)
                        .OrderBy(m => m.Name)
                        .ThenBy(m => m.Genre!.Name)
                        .ToListAsync();

    public async Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId)
        => (await _movies.GetByGenreAsync(genreId)).ToList();
}