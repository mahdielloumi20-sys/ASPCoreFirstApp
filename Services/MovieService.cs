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


    public async Task<PaginatedList<Movie>> GetAvailableByGenreAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        page = Math.Max(1, page);

        IQueryable<Movie> query = _movies.Query()
                                         .Include(m => m.Genre)
                                         .Where(m => m.IsAvailable && m.GenreId == genreId);
        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "id"        => query.OrderBy(m => m.Id),
            "id_desc"   => query.OrderByDescending(m => m.Id),
            _           => query.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };

        // SQL de la page demandée (la requête n'est pas exécutée ici)
        Console.WriteLine("=== SQL (requête n°4, ToQueryString) ===");
        Console.WriteLine(query.Skip((page - 1) * pageSize).Take(pageSize).ToQueryString());

        return await PaginatedList<Movie>.CreateAsync(query, page, pageSize);
    }

    public async Task<IReadOnlyList<Movie>> GetAvailableByGenreToListTooEarlyAsync(
        Guid genreId, int page, int pageSize)
    {
        var everything = _movies.Query().Include(m => m.Genre);

        Console.WriteLine("=== SQL (ToList trop tôt) ===");
        Console.WriteLine(everything.ToQueryString());

        var all = await everything.ToListAsync();   

        return all.Where(m => m.IsAvailable && m.GenreId == genreId)   
                  .OrderBy(m => m.Name).ThenBy(m => m.Id)
                  .Skip((page - 1) * pageSize)
                  .Take(pageSize)
                  .ToList();
    }
}