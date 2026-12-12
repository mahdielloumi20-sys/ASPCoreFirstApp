using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public class MovieService : IMovieService
{
        private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _uow;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres, IUnitOfWork uow)
    {
        _movies = movies;
        _genres = genres;
        _uow = uow;
    }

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

    public async Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync()
    {
        var query = _movies.Query()
                           .OrderBy(m => m.Name)
                           .Select(m => new MovieListItemVm
                           {
                               Name = m.Name,
                               GenreName = m.Genre!.Name,
                               IsAvailable = m.IsAvailable
                           });

        Console.WriteLine("=== SQL (n°5, Select) ===");
        Console.WriteLine(query.ToQueryString());

        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync()
    {
        var countsQuery = _movies.Query()
                                 .GroupBy(m => m.GenreId)
                                 .Select(g => new { GenreId = g.Key, Count = g.Count() });

        Console.WriteLine("=== SQL (n°6, GroupBy) ===");
        Console.WriteLine(countsQuery.ToQueryString());

        var counts = (await countsQuery.ToListAsync())
                     .ToDictionary(c => c.GenreId, c => c.Count);

        var genres = await _genres.GetAllAsync();

        return genres
            .Select(g => new GenreMovieCountVm
            {
                GenreName = g.Name,
                MovieCount = counts.GetValueOrDefault(g.Id)
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    public async Task<IReadOnlyList<MovieListItemVm>> SearchAsync(
        string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(k));
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        var projected = query.OrderBy(m => m.Name).ThenBy(m => m.Id)
                             .Select(m => new MovieListItemVm
                             {
                                 Name = m.Name,
                                 GenreName = m.Genre!.Name,
                                 IsAvailable = m.IsAvailable
                             });

        Console.WriteLine("=== SQL (n°7, recherche) ===");
        Console.WriteLine(projected.ToQueryString());

        return await projected.ToListAsync();
    }

    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        var exists = await _genres.Query().AnyAsync(g => g.Id == genreId);
        if (!exists)
            return false;

        return await _movies.Query().AllAsync(m => m.GenreId != genreId);
    }

    public async Task<PaginatedList<Movie>> GetPagedAsync(string? sortOrder, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _movies.Query().Include(m => m.Genre);

        query = sortOrder switch
        {
            "id_desc"    => query.OrderByDescending(m => m.Id),
            "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
            "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
            _            => query.OrderBy(m => m.Id)
        };

        return await PaginatedList<Movie>.CreateAsync(query, page, pageSize);
    }

    public async Task<Movie?> GetByIdAsync(int id)
        => await _movies.Query().FirstOrDefaultAsync(m => m.Id == id);

    public async Task<Movie?> GetWithGenreAsync(int id)
        => await _movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;         
        await _movies.AddAsync(movie);
        await _uow.SaveCatalogAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
    {
        var existing = await _movies.GetByIdAsync(id);   
        if (existing is null)
            return false;

        existing.Name = name;
        existing.GenreId = genreId;
        await _uow.SaveCatalogAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null)
            return false;

        _movies.Remove(movie);
        await _uow.SaveCatalogAsync();
        return true;
    }
}