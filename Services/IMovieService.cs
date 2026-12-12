using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;

namespace ASPCoreFirstApp.Services;

public interface IMovieService
{
    // 1. Films d'un genre choisi par l'utilisateur (par nom)
    Task<IReadOnlyList<Movie>> GetByGenreNameAsync(string genreName);

    // 2. Tous les films, triés par nom puis par genre
    Task<IReadOnlyList<Movie>> GetAllOrderedAsync();

    // 3. Films d'un genre, par identifiant
    Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId);

    // 4. Films disponibles d'un genre, avec tri et pagination
    Task<PaginatedList<Movie>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize);

    // ToList() placé trop tôt 
    Task<IReadOnlyList<Movie>> GetAvailableByGenreToListTooEarlyAsync(Guid genreId, int page, int pageSize);

    // 5. Projection vers un ViewModel (sans exposer l'entité)
    Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync();

    // 6. Nombre de films par genre (genres vides inclus), du plus fourni au moins fourni
    Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync();

    // 7. Recherche à filtres optionnels, insensible à la casse
    Task<IReadOnlyList<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

    // 8. Vrai uniquement si le genre existe et ne contient aucun film
    Task<bool> CanDeleteGenreAsync(Guid genreId);

    // --- Pour MovieController (liste et CRUD) ---
    Task<PaginatedList<Movie>> GetPagedAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetByIdAsync(int id);         
    Task<Movie?> GetWithGenreAsync(int id);     
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(int id, string name, Guid genreId);
    Task<bool> DeleteAsync(int id);    
}