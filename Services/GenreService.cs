using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IUnitOfWork _uow;

    public GenreService(IGenericRepository<Genre> genres, IUnitOfWork uow)
    {
        _genres = genres;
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
}