# TP4 – Réponses aux questions

> Remarque : `ApplicationDbContext` est le contexte du catalogue (le `CatalogDbContext` du sujet).

## Q1. InvalidOperationException à la résolution du repository

**Erreur observée**

`InvalidOperationException: Unable to resolve service for type 'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate 'ASPCoreFirstApp.Repositories.GenericRepository`1[ASPCoreFirstApp.Models.Movie]'.`

**Explication**

- `GenericRepository<T>` demande un `DbContext` (la classe de base) dans son constructeur.
- `AddDbContext<ApplicationDbContext>` et `AddDbContext<RentalDbContext>` n'enregistrent que ces deux types concrets, jamais `DbContext` lui-même : le conteneur d'injection n'a rien à fournir.
- L'erreur n'apparaît pas au démarrage : le type générique ouvert `IGenericRepository<>` n'est construit qu'à la première demande.
- Même avec un alias `DbContext → ApplicationDbContext`, la solution serait fausse : le catalogue (`Movie`, `Genre`) et la location (`Customer`, `Rental`, `MembershipType`) sont dans deux bases différentes, et une seule inscription de `DbContext` ne peut servir qu'un des deux contextes.

**Solution retenue**

Le repository reçoit tous les contextes (`IEnumerable<DbContext>`) et choisit celui dont le modèle contient l'entité `T` :
`contexts.First(c => c.Model.FindEntityType(typeof(T)) != null)`.
Les deux contextes sont enregistrés comme alias (`AddScoped<DbContext>(sp => sp.GetRequiredService<...>())`), donc le repository partage la même instance que le reste de la requête.

**Justification et alternatives**

- *Paramètre de type supplémentaire `TContext`* (`IGenericRepository<T, TContext>`) : explicite et vérifié à la compilation, mais il change la signature imposée par le sujet (`IMovieRepository : IGenericRepository<Movie>`) et oblige la couche service à connaître les contextes, donc un détail d'infrastructure.
- *Repositories spécifiques par contexte* : simple, mais duplique le code et fait perdre l'intérêt du repository générique.
- La solution retenue garde `IGenericRepository<T>` à un seul paramètre. Elle repose sur une règle vraie dans ce projet : chaque entité appartient à un seul contexte (règle du TP3 : « chaque DbContext gère ses propres tables »).

**Limites**

- Si une entité figurait dans deux modèles, le premier contexte trouvé serait pris (ambiguïté).
- Demander un `DbContext` seul à l'injection renvoie désormais le dernier contexte enregistré : on n'injecte donc jamais `DbContext` directement, seulement `IEnumerable<DbContext>`.

**Vérification** : une route de test a retourné à la fois les films (catalogue) et les clients (location) via `IGenericRepository<Movie>` et `IGenericRepository<Customer>`.

## Ce qui n'a pas marché et comment je l'ai résolu

- **Q1** : l'`InvalidOperationException` ci-dessus, résolue en laissant le repository choisir son contexte.