using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieService _movies;
    private readonly IUnitOfWork _uow;

    public GenreService(IGenericRepository<Genre> genres, IMovieService movies, IUnitOfWork uow)
    {
        _genres = genres;
        _movies = movies;
        _uow = uow;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync()
        => await _genres.Query().ToListAsync();

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _uow.SaveCatalogAsync();
    }
    public async Task<IReadOnlyList<Genre>> GetAllOrderedAsync()
        => await _genres.Query().OrderBy(g => g.Name).ToListAsync();
    private const string NotEmptyMessage = "Ce genre contient des films : il ne peut pas être supprimé.";

    public async Task<Genre?> GetByIdAsync(Guid id)
        => await _genres.Query().FirstOrDefaultAsync(g => g.Id == id);

    public async Task<bool> UpdateAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);   
        if (genre is null)
            return false;

        genre.Name = name;
        await _uow.SaveCatalogAsync();
        return true;
    }

    public Task<bool> CanDeleteAsync(Guid id)
        => _movies.CanDeleteGenreAsync(id);           

    public async Task<ServiceResult> DeleteAsync(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre is null)
            return ServiceResult.NotFound();
        if (!await _movies.CanDeleteGenreAsync(id))
            return ServiceResult.Fail(NotEmptyMessage);

        try
        {
            _genres.Remove(genre);
            await _uow.SaveCatalogAsync();
        }
        catch (DbUpdateException)
        {
            return ServiceResult.Fail(NotEmptyMessage);
        }

        return ServiceResult.Ok();
    }
}