using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IMovieService
{
    // 1. Films d'un genre choisi par l'utilisateur (par nom)
    Task<IReadOnlyList<Movie>> GetByGenreNameAsync(string genreName);

    // 2. Tous les films, triés par nom puis par genre
    Task<IReadOnlyList<Movie>> GetAllOrderedAsync();

    // 3. Films d'un genre, par identifiant
    Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId);
}