using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task CreateAsync(Genre genre);
    Task<IReadOnlyList<Genre>> GetAllOrderedAsync();
    Task<Genre?> GetByIdAsync(Guid id);                
    Task<bool> UpdateAsync(Guid id, string name);      
    Task<bool> CanDeleteAsync(Guid id);               
    Task<ServiceResult> DeleteAsync(Guid id);
}