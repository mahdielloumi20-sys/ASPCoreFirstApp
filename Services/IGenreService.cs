using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task CreateAsync(Genre genre);
    Task<IReadOnlyList<Genre>> GetAllOrderedAsync();
}