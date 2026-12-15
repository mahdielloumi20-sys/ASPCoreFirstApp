# TP4 – Réponses aux questions

## Sommaire

- [I.1 Règle de dépendance](#i1--règle-de-dépendance-controller--service--repository--dbcontext)
- [Q1 Résolution du repository](#q1-invalidoperationexception-à-la-résolution-du-repository) · [Q2 SaveChanges](#q2-où-appeler-savechangesasync-) · [Q3 IReviewRepository](#q3-pourquoi-ireviewrepository-nhérite-pas-digenericrepositoryt)
- [I.4 SQL de la requête n°4](#i4--requête-n4--sql-généré-toquerystring) · [Q4 Deux contextes](#q4-historique-des-locations-à-travers-deux-contextes) · [Q5 Singleton](#q5-movieservice-enregistré-en-singleton--captive-dependency)
- [Q6 Emplacement d'Identity](#q6-où-placer-identity-) · [II.1 Migration](#ii1--migration-didentity) · [Q7 Ordre des middlewares](#q7-inversion-de-useauthentication-et-useauthorization)
- [Q8 Inscription sur deux bases](#q8-inscription--écritures-dans-deux-bases) · [II.3 Rôles et administrateur](#ii3--rôles-et-compte-administrateur-au-démarrage)
- [II.4 Autorisation et Q9](#ii4--règles-dautorisation-appliquées) · [Q10 Concurrence](#q10-deux-clients-louent-le-même-film-en-même-temps) · [Q11 IDOR](#q11-détail-dune-location--lecture-de-la-location-dun-autre-client)
- [III Scénario](#iii-scénario-complet) · [Ce qui n'a pas marché](#ce-qui-na-pas-marché-et-comment-je-lai-résolu)

> Remarque : `ApplicationDbContext` est le contexte du catalogue (le `CatalogDbContext` du sujet).

## I.1 – Règle de dépendance : Controller → Service → Repository → DbContext

Les cinq contrôleurs (`Genre`, `Customer`, `Review`, `Movie`, `Rental`) dépendent uniquement d'interfaces de services (`IGenreService`, `ICustomerService`, `IReviewService`, `IMovieService`, `IRentalService`).

**Vérification** (aucun résultat attendu) :

`Select-String -Path "Controllers\*.cs" -Pattern "DbContext|IMongo"` → aucun résultat.

**Ce qui reste dans les contrôleurs** : uniquement la couche présentation (liaison HTTP avec `[Bind]`, `ModelState`, `SelectList`, redirections, `TempData`).
**Limite connue** : les services utilisent les méthodes d'extension asynchrones d'EF Core (`ToListAsync`, `Include`...) sur les `IQueryable` fournis par les repositories, sans jamais référencer un `DbContext`.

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

## Q2. Où appeler `SaveChangesAsync()` ?

**Choix : dans une classe dédiée, un Unit of Work, appelée par la couche Service.**

| Emplacement | Verdict |
|---|---|
| Dans le repository | Rejeté : chaque opération serait validée à part. Un cas d'usage qui modifie deux entités ferait deux transactions, donc un état partiel possible si la seconde échoue. Le repository doit rester une abstraction de collection. |
| Dans le service, via le `DbContext` | Rejeté : il violerait la règle `Controller → Service → Repository → DbContext` (le service connaîtrait l'infrastructure). |
| Dans un Unit of Work | Retenu : le service décide du moment de la validation sans voir le `DbContext`, et toutes les modifications d'un contexte partent dans une seule transaction (`SaveChanges` est atomique par contexte). |

**Adaptation aux deux bases :** `IUnitOfWork` expose `SaveCatalogAsync()` et `SaveRentalAsync()`. Ce sont deux transactions indépendantes, car une transaction ne couvre pas deux bases. Les deux méthodes rendent visible, dans le code du service, qu'une opération touchant les deux bases n'est pas atomique (voir Q8 et Q10).

**Durée de vie :** `Scoped`, comme les `DbContext`, pour que le repository et le Unit of Work partagent le même suivi d'entités pendant une requête.

## Q3. Pourquoi `IReviewRepository` n'hérite pas d'`IGenericRepository<T>`

`IGenericRepository<T>` est conçu pour EF Core. Les avis sont dans MongoDB, dont le modèle diffère sur plusieurs points :

- **Pas de `DbContext`** : l'accès se fait par `IMongoCollection<Review>`. L'entité `Review` n'appartient à aucun des deux contextes EF.
- **Pas de suivi d'entités** : en EF, `AddAsync`, `Update` et `Remove` modifient seulement l'état des entités, et l'écriture a lieu au `SaveChanges`. Avec le driver MongoDB, chaque appel (`InsertOneAsync`, `ReplaceOneAsync`, `DeleteOneAsync`) est exécuté tout de suite. Implémenter `Update` et `Remove` génériques donnerait une promesse fausse (une validation différée qui n'existe pas) et violerait le principe de substitution : un code qui attend un `IGenericRepository<T>` supposerait un `Save` ultérieur.
- **Pas de Unit of Work** : un document s'écrit de façon atomique, et les transactions multi-documents exigent un replica set.
- **Identifiant** : un `ObjectId` (`string`), alors que `GetByIdAsync(object id)` est pensé pour les clés d'EF.

**Preuve** : en résolvant `IGenericRepository<Review>`, l'application lève
`InvalidOperationException: Aucun DbContext enregistré ne gère l'entité Review.`

`IReviewRepository` expose à la place des opérations propres aux avis : `GetByMovieAsync`, `InsertAsync` (le nom signale l'écriture immédiate) et `GetAverageRatingAsync` (calcul côté serveur par un pipeline d'agrégation).

## I.4 – Requête n°4 : SQL généré (`ToQueryString()`)

Méthode : `MovieService.GetAvailableByGenreAsync(genreId, sortOrder, page, pageSize)`.

**Version correcte** (tout en SQL) :

```sql
-- coller ici le SQL de « === SQL (requête n°4, ToQueryString) === »
```

La pagination est traduite par `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY` (dernières lignes). Le filtre `IsAvailable` et `GenreId` est dans le `WHERE`, le tri dans le `ORDER BY`. `ThenBy(m => m.Id)` rend l'ordre déterministe.
`PaginatedList.CreateAsync` envoie en plus une requête `COUNT(*)` pour le total des pages (non affichée ici).

**Version avec `ToList()` trop tôt** (`GetAvailableByGenreToListTooEarlyAsync`) :

```sql
-- coller ici le SQL de « === SQL (ToList trop tôt) === »
```

| | ToList à la fin | ToList trop tôt |
|---|---|---|
| `WHERE` | dans le SQL | absent : filtre fait en C# |
| `ORDER BY` | dans le SQL | absent : tri fait en C# |
| `OFFSET/FETCH` | dans le SQL | absent : pagination faite en C# |
| Lignes transférées | une page | **toute la table** |
| Exécution | une seule, à `ToListAsync()` (différée jusque-là) | immédiate dès le premier `ToListAsync()` ; les opérateurs suivants sont du LINQ to Objects |

Les deux versions renvoient le même résultat, mais la seconde ne passe pas à l'échelle : avec 1 million de films, elle les charge tous en mémoire pour en afficher 5.

## Q4. Historique des locations à travers deux contextes

**Pourquoi un `join` LINQ entre `Rental` et `Movie` n'est pas traduisible en un seul SQL**

- `Rental` est dans `RentalDbContext` (base `CinemaRentalDb`) et `Movie` dans `ApplicationDbContext` (base `CinemaDb`).
- Une requête LINQ est traduite en **une seule commande SQL, exécutée sur la connexion d'un seul contexte**. Aucune connexion ne voit les deux tables.
- Ce que j'ai observé en essayant :
  `InvalidOperationException: <message exact copié>`.
- Il n'y a pas non plus de clé étrangère entre les deux bases (`Rental.MovieId` est une référence logique).

**Stratégie retenue : deux requêtes puis assemblage en mémoire** (`RentalService.GetRentalHistoryAsync`)

1. Requête 1 sur `CinemaRentalDb` : les locations du client (`Id`, `MovieId`, `RentedAt`), triées par date décroissante.
2. Requête 2 sur `CinemaDb` : les titres de **tous** les films concernés en une seule fois :
   `WHERE [m].[Id] IN (...)`, ramenés dans un dictionnaire `Id → titre`.
3. Assemblage en C# : pour chaque location, `titles.GetValueOrDefault(MovieId, "(film supprimé)")`.

**Risque évité : le N+1**

Charger le film dans une boucle (`foreach (var r in rentals) await GetByIdAsync(r.MovieId)`) envoie 1 requête pour les locations puis **une requête par location**.
Mesure sur le client n°<…> (<N> locations) : version correcte = 2 requêtes ; version naïve = <N+1> requêtes (`Executed DbCommand` dans le terminal).
Le résultat est identique, mais le nombre d'allers-retours vers la base croît avec N.

**Limites assumées**

- Les deux requêtes ne lisent pas un instantané cohérent : un film peut être supprimé entre les deux. D'où `"(film supprimé)"`.
- Une location peut référencer un film inexistant (pas de clé étrangère inter-bases).

## Q5. `MovieService` enregistré en singleton : captive dependency

**Expérience 1 : validation par défaut (mode Development)**

`AddSingleton<IMovieService, MovieService>()` empêche l'application de démarrer :

`<message copié>` (« Cannot consume scoped service 'IMovieRepository' from singleton 'IMovieService' »).

**Expérience 2 : validation désactivée** (`ValidateScopes = false`, `ValidateOnBuild = false`, comme par défaut en production)

L'application démarre. 30 requêtes simultanées sur une route qui appelle le service 20 fois donnent `<N>` réponses 500 et `<M>` réponses 200, avec dans le terminal :
`InvalidOperationException: A second operation was started on this context instance before a previous operation completed.`

**Explication**

- `MovieService` dépend de `IMovieRepository` et `IGenericRepository<Genre>`, qui dépendent d'un `DbContext` enregistré **Scoped** (une instance par requête HTTP).
- Un singleton n'est construit **qu'une fois**, au premier usage : il capture alors les dépendances de cet instant et les garde jusqu'à l'arrêt de l'application. C'est une **captive dependency** : un service scoped (durée de vie courte) devient prisonnier d'un service plus long.
- Le `DbContext` capturé est partagé par **toutes** les requêtes et tous les utilisateurs. Or il n'est pas thread-safe (une opération à la fois), d'où l'exception en cas de requêtes simultanées. Il garde aussi en mémoire toutes les entités qu'il suit : données périmées et mémoire qui grossit sans fin.
- En développement, `ValidateScopes` et `ValidateOnBuild` détectent le problème au démarrage. En production ces contrôles sont désactivés par défaut : le bogue n'apparaît que sous charge, de façon intermittente, ce qui est le plus difficile à diagnostiquer.

**Règle** : un service ne doit pas avoir une durée de vie plus longue que celles de ses dépendances (singleton ⟶ ne dépend que de singletons ; scoped ⟶ scoped ou singleton ; transient ⟶ tout).

**Solution retenue** : `AddScoped<IMovieService, MovieService>()`. Après correction, la même rafale de requêtes donne 100 % de réponses 200.

## Q6. Où placer Identity ?

**Choix : un troisième contexte dédié, `AppIdentityDbContext` (base `CinemaIdentityDb`).**

| Option | Verdict |
|---|---|
| Dans `ApplicationDbContext` (catalogue) | Rejeté : le catalogue ne gère que `Movie` et `Genre`. Y mettre mots de passe hachés et rôles mélange sécurité et données du catalogue. |
| Dans `RentalDbContext` (location) | Tentant (`CustomerId` pourrait être une vraie clé étrangère et l'inscription serait atomique), mais rejeté : un compte n'est pas un client (l'administrateur n'est pas client), et le schéma d'Identity évoluerait avec celui de la location. |
| Contexte dédié | Retenu : une responsabilité par contexte (catalogue, location, identité). L'authentification est transversale : elle concerne aussi bien un client qu'un administrateur. |

**Coût assumé :** `ApplicationUser.CustomerId` référence un `Customer` d'une autre base : aucune clé étrangère possible (SQL Server n'a pas de contrainte entre bases, EF ne modélise pas de relation entre contextes). C'est une référence logique, que l'application doit garder cohérente (voir Q8). L'inscription écrit dans deux bases, donc elle n'est plus atomique.


## II.1 – Migration d'Identity

Migration `InitialIdentity` du contexte `AppIdentityDbContext` (dossier `Migrations/Identity`), appliquée à la base `CinemaIdentityDb`.

**Tables `AspNet*` créées**

![Tables AspNet*](captures/II1_tables_aspnet.png)

**Colonnes personnalisées de `AspNetUsers` : `City` et `CustomerId`**

![Colonnes de AspNetUsers](captures/II1_colonnes_aspnetusers.png)

## Q7. Inversion de `UseAuthentication` et `UseAuthorization`

**Rôle de chaque middleware**
- `UseAuthentication` lit le cookie de connexion et remplit `HttpContext.User` (qui est l'utilisateur).
- `UseAuthorization` lit `HttpContext.User` et les métadonnées de l'endpoint (`[Authorize]`, `RequireAuthorization`) pour décider si la requête peut continuer.

**Expérience** : route temporaire `GET /test-auth` protégée par `RequireAuthorization()`, compte `test@example.com`.

| Ordre | Utilisateur connecté | Utilisateur anonyme |
|---|---|---|
| `UseAuthentication` puis `UseAuthorization` (correct) | 200, JSON `{name: "test@example.com", authenticated: true}` | 302 vers `/Identity/Account/Login?ReturnUrl=%2Ftest-auth` |
| `UseAuthorization` puis `UseAuthentication` (inversé) | **302 vers la page de connexion, bien que connecté** (`<code observé>`) | 302 vers la page de connexion |

**Explication** : quand l'autorisation s'exécute avant l'authentification, `HttpContext.User` est encore anonyme : l'utilisateur est refusé, même avec un cookie valide. L'authentification s'exécute ensuite et remplit `User`, mais trop tard. Le menu (`_LoginPartial`), rendu après les deux middlewares, affiche alors « Bonjour <email> » : <observation du menu>.

**Conclusion** : l'ordre est `UseRouting` → `UseAuthentication` → `UseAuthorization` → endpoints. Le bogue est silencieux (aucune exception) : seuls des utilisateurs légitimes se voient refuser l'accès.


## Q8. Inscription : écritures dans deux bases

**Les écritures.** L'inscription écrit dans `CinemaIdentityDb` (compte), puis `CinemaRentalDb` (client), puis de nouveau `CinemaIdentityDb` (lier `CustomerId`, connu seulement après l'insertion du client). Aucune transaction ne couvre les deux bases.
Le compte est créé **avant** le client : les échecs fréquents (mot de passe refusé, e-mail déjà pris) sont détectés par Identity à la création du compte et n'ont encore rien écrit dans la base de location.
Le `Customer` est créé avec l'abonnement Standard, et jamais rattaché à un client existant d'après l'e-mail (l'e-mail n'est pas confirmé : usurpation possible).
(Remarque : Customer vit dans `RentalDbContext` depuis le TP3, et non dans le catalogue comme le dit le sujet.)

**Que se passe-t-il si la seconde écriture échoue ?** (panne simulée de `CinemaRentalDb` pour les adresses contenant « echec »)
- Le compte existe dans Identity avec `CustomerId = NULL`, aucun client n'existe : **compte orphelin**, état incohérent entre les deux bases.
- L'utilisateur est bloqué : se réinscrire avec la même adresse est refusé (« déjà pris »), il peut se connecter mais ne pourra pas louer.

**Stratégie 1 : compensation.** Si l'écriture 2 ou 3 échoue, on défait : suppression du client (s'il a été créé) puis du compte.
**Stratégie 2 : création paresseuse.** L'inscription ne crée que le compte ; le client est créé à la première location si `CustomerId` est vide.

| | Compensation | Création paresseuse |
|---|---|---|
| Cohérence à l'inscription | Oui (compte + client, ou rien) | Pas de client avant la 1re location |
| Risque | La compensation peut échouer (même panne) | Première location plus lente ou en échec ; deux locations simultanées d'un nouvel utilisateur peuvent créer deux clients |
| Scénario du sujet (« utilisateur + client créés ») | Respecté | Non respecté à l'inscription |

**Choix retenu : compensation + création paresseuse en filet de sécurité.**
- `AccountService.RegisterAsync` : compte, client, liaison ; en cas d'échec, `CompensateAsync` supprime client puis compte (chaque étape dans son propre `try/catch`, erreurs journalisées en `Critical`), et renvoie un message d'erreur à l'utilisateur.
- `AccountService.EnsureCustomerAsync(userId)` : idempotent. Crée et lie un client seulement s'il manque. Elle répare les comptes créés avant cette fonctionnalité, les comptes dont la compensation a échoué, et sert au compte administrateur.

**Observations** (à remplacer par les tiennes) : après la panne simulée avec compensation, aucune ligne dans `AspNetUsers` ni `rental.Customers` pour `echec2@example.com`, message d'erreur affiché à l'utilisateur ; `EnsureCustomerAsync` appelée deux fois renvoie deux fois le même identifiant, et répare `echec1@example.com`.

**Limites.** Si la compensation échoue aussi, un compte sans client subsiste ; il peut se connecter et est réparé à sa première location (`EnsureCustomerAsync`), mais ne peut pas se réinscrire avec la même adresse. Une vraie solution de production utiliserait un *outbox* ou une file de messages (traitement asynchrone et rejouable).

## II.3 – Rôles et compte administrateur au démarrage

`IdentitySeeder.SeedAsync` (appelé dans `Program.cs` avant `app.Run()`) :
1. crée les rôles `Admin` et `Customer` s'ils n'existent pas (`RoleManager`) ;
2. crée le compte `admin@cinema.local` s'il n'existe pas (`UserManager`) et lui donne le rôle `Admin`.
Il est **idempotent** : il s'exécute à chaque démarrage et ne crée que ce qui manque.
Il passe par du code et non par `HasData`, car un compte exige un mot de passe haché et des champs calculés par `UserManager`.

**Le mot de passe de l'administrateur n'est ni dans le code ni dans un `appsettings.json` versionné.**

- L'e-mail (non secret) est dans `appsettings.json` : `"SeedAdmin": { "Email": "admin@cinema.local" }`.
- Le mot de passe est dans les **User Secrets**, stockés hors du projet (`%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`) :

```powershell
dotnet user-secrets init
dotnet user-secrets set "SeedAdmin:Password" "<mot de passe>"
```

- Lecture dans le code : `var password = config["SeedAdmin:Password"];` (`IConfiguration` fusionne `appsettings.json`, les User Secrets en environnement `Development`, puis les variables d'environnement).
- En production : variable d'environnement `SeedAdmin__Password` (deux soulignés pour le `:`).
- Si la valeur manque, le seed journalise un avertissement et n'crée pas l'admin (l'application démarre quand même).

**Vérifié** : `git grep` ne trouve le mot de passe dans aucun fichier ; seul `ASPCoreFirstApp.csproj` contient la ligne `UserSecretsId` (un identifiant, pas un secret).
Un secret commité une fois reste lisible dans l'historique Git même après suppression : il faut alors le changer.


## II.4 – Règles d'autorisation appliquées

| Ressource | Règle | Mise en œuvre |
|---|---|---|
| Liste et détails des films | Anonyme | `[AllowAnonymous]` sur `Index` et `Details` |
| Création, édition, suppression de Movie / Genre | Rôle Admin | `[Authorize(Roles = AppRoles.Admin)]` |
| Louer un film | Utilisateur authentifié | `[Authorize]` |
| Liste des clients (adaptation) | Rôle Admin | `[Authorize(Roles = AppRoles.Admin)]` : la liste expose les e-mails de tous les clients |

**Tests** (statut HTTP observé, redirections non suivies) :

| URL | Anonyme | Client (`ok3@…`) | Admin |
|---|---|---|---|
| `/Movie`, `/Movie/Details/1` | 200 | 200 | 200 |
| `/Movie/Create` | 302 → `/Identity/Account/Login?ReturnUrl=%2FMovie%2FCreate` | 302 → `/Identity/Account/AccessDenied?ReturnUrl=%2FMovie%2FCreate` | 200 |
| `/Genre/Create` | 302 → Login | 302 → AccessDenied | 200 |
| `/Customer` | 302 → Login | 302 → AccessDenied | 200 |
| `/Rental/Create?movieId=1` | 302 → Login | 200 | 200 |

## Q9. Anonyme et connecté sans le bon rôle sur une action `[Authorize(Roles = "Admin")]`

| Cas | Ce qui se passe | Réponse HTTP observée |
|---|---|---|
| **Non connecté** | L'autorisation échoue car l'utilisateur est inconnu : c'est un *challenge* (équivalent d'un **401 Unauthorized**) | **302 Found** vers `/Identity/Account/Login?ReturnUrl=...` |
| **Connecté sans le rôle** | L'utilisateur est connu mais n'a pas le droit : c'est un *forbid* (équivalent d'un **403 Forbidden**) | **302 Found** vers `/Identity/Account/AccessDenied?ReturnUrl=...` (puis 200 sur la page d'accès refusé) |

**Pourquoi des redirections et pas 401 / 403** : le schéma d'authentification par cookie d'Identity est conçu pour des pages web. Il convertit le 401 en redirection vers la page de connexion et le 403 en redirection vers la page d'accès refusé. Une API à jeton (JWT) renverrait directement 401 et 403.
**Différence utile** : l'anonyme peut se connecter et réessayer (la page de connexion a du sens) ; le client déjà connecté n'a aucun intérêt à se reconnecter, il reçoit un message d'accès refusé.

## II.4 – `UserManagement` (liste des utilisateurs)

`UserManagementController` (`[Authorize(Roles = AppRoles.Admin)]`) → `IAccountService.GetUsersAsync()` → `UserManager.Users`.
La requête **projette** uniquement `Email` et `City` vers `UserListItemVm` : le `PasswordHash` et le `SecurityStamp` ne sont jamais chargés.
Le lien « Utilisateurs » du menu n'apparaît que pour l'administrateur (`User.IsInRole("Admin")`) ; il n'est qu'un confort, la protection réelle étant l'attribut côté serveur.

| Profil | `/UserManagement` |
|---|---|
| Anonyme | 302 → Login |
| Client | 302 → AccessDenied |
| Admin | 200, e-mails et villes affichés |


## II.4 – Édition et suppression de `Genre` (réservées à l'Admin)

`GenreController.Edit` et `Delete` (`[Authorize(Roles = AppRoles.Admin)]`), via `IGenreService`.
La suppression utilise `CanDeleteGenreAsync` (requête n°8) : on refuse avec un message métier si le genre contient des films.
Deux protections complémentaires : 1) la vérification du service ; 2) la clé étrangère `Restrict` de la base, dont l'exception `DbUpdateException` est interceptée et convertie en le même message (cas d'un film ajouté entre la vérification et la suppression).

| Test | Résultat |
|---|---|
| Supprimer un genre vide | Genre supprimé, message de succès |
| Supprimer un genre qui contient des films (page de confirmation) | Avertissement, bouton « Supprimer » absent |
| Forcer le POST sur un genre qui contient des films | Refusé : « Ce genre contient des films... », aucune ligne supprimée |
| Anonyme / client sur `/Genre/Edit/<id>` | 302 → Login / 302 → AccessDenied |


## Q10. Deux clients louent le même film en même temps

**Scénario** (reproduit en élargissant la fenêtre avec un `Task.Delay(8 s)` temporaire entre la lecture et l'écriture)

| Instant | Client A | Client B | `Movies.IsAvailable` |
|---|---|---|---|
| T1 | lit le film : disponible | | true |
| T2 | | lit le film : disponible | true |
| T3 | `UPDATE ... SET IsAvailable = 0 WHERE Id = <id>` (1 ligne) | | false |
| T4 | crée sa location | | false |
| T5 | | `UPDATE ... WHERE Id = <id>` (1 ligne, **aucune erreur**) | false |
| T6 | | crée sa location | false |

**Observé** : les deux utilisateurs ont reçu « Film loué avec succès » ; `rental.Rentals` contient **deux lignes** pour le même `MovieId` (CustomerId `<…>` et `<…>`).
**Cause** : défaut « vérifier puis agir » (*check-then-act*, race condition). La condition du `UPDATE` ne porte que sur `Id` ; aucune contrainte de la base n'est violée (pas d'unicité possible sur `Rentals.MovieId` : le film est dans une autre base).

**Protection : concurrence optimiste avec `RowVersion`** (`[Timestamp] public byte[] RowVersion` sur `Movie`, migration `AddRowVersionToMovie`).
Le `UPDATE` devient :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0 OUTPUT INSERTED.[RowVersion]
WHERE [Id] = @p1 AND [RowVersion] = @p2;
```

**Comportement attendu quand `DbUpdateConcurrencyException` est levée** : la version lue par le second client n'est plus celle de la base, donc **0 ligne** est modifiée et EF lève l'exception. `RentalService` l'intercepte, **ne crée aucune location**, journalise un avertissement et renvoie « Ce film vient d'être loué par un autre client. ». L'utilisateur retombe sur la page du film, qui s'affiche « Indisponible ». Observé : une seule location dans `rental.Rentals`.

**Alternatives** : `[ConcurrencyCheck]` sur `IsAvailable` (même principe, mais détecte seulement ce champ) ; concurrence pessimiste (verrou de ligne, au risque d'attentes et d'interblocages) ; un nouvel essai (recharger le film, revérifier `IsAvailable`, ce qui aboutit ici au même message) ; un `lock` C# est sans effet dès que plusieurs instances de l'application tournent.

**Limite** : la protection couvre l'écriture dans le catalogue ; la location dans l'autre base reste une écriture séparée, compensée (étape précédente) en cas d'échec.


## Q11. Détail d'une location : lecture de la location d'un autre client

**Action ajoutée** : `GET /Rental/Details/{id}` (`[Authorize]`), qui affiche film, client (nom, e-mail) et date.

**Version vulnérable** : `GetRentalDetailsAsync(int rentalId)` renvoyait la location correspondant à l'identifiant, sans regarder à qui elle appartient.

**Attaque** : connecté en `ok3@example.com`, j'ai remplacé dans l'URL l'identifiant de ma location (`/Rental/Details/<A>`) par celui de l'administrateur (`/Rental/Details/<B>`). La page s'est affichée avec le film, le nom et l'**adresse e-mail** de l'administrateur. Les identifiants étant des entiers consécutifs, un attaquant peut les parcourir pour aspirer toutes les locations. (capture : `docs/captures/Q11_idor.png`)

**Cause** : `[Authorize]` ne dit que « l'utilisateur est connecté », pas « cet objet lui appartient ». L'identifiant de l'URL est une entrée modifiable.

**Nom de la vulnérabilité** : **IDOR** (*Insecure Direct Object Reference*), catégorie **Broken Access Control** (OWASP Top 10, A01). Élévation de privilèges **horizontale** : accès aux données d'un autre utilisateur de même niveau.

**Correction** : `GetRentalDetailsAsync(int rentalId, string userId)` (`RentalService`) :
1. le `CustomerId` du compte est lu côté serveur (identité de la session, jamais de l'URL) ;
2. le contrôle de propriété est **dans la requête** : `WHERE Id = @rentalId AND CustomerId = @ownerId` ; la ligne d'un autre n'est même pas lue ;
3. l'absence de résultat donne **404**, identique pour « n'existe pas » et « appartient à un autre » : aucune information sur l'existence des identifiants n'est divulguée (un 403 permettrait de les énumérer).

**Vérifié** : `ok3` sur sa propre location → 200 ; `ok3` sur celle de l'admin → 404, identique à un identifiant inexistant ; idem dans l'autre sens ; anonyme → 302 vers la connexion.

**Défenses complémentaires** (non suffisantes seules) : des identifiants non devinables (`Guid`) rendent l'énumération impraticable mais pas l'accès si l'identifiant fuit ; masquer le lien dans l'interface ne protège rien.

## III. Scénario complet

Base remise à zéro avant le déroulé (aucune location, tous les films disponibles). Comptes : `scenario@example.com` (client créé à la ligne 3) et `admin@cinema.local` (seed, mot de passe dans les User Secrets).

| N° | Scénario | Résultat attendu | Résultat observé | Preuve |
|---|---|---|---|---|
| 1 | Anonyme ouvre le catalogue | Liste affichée, pas de lien « Mes locations » | Conforme : HTTP 200, aucun « Mes locations » dans le menu | ![](captures/III_1_catalogue_anonyme.png) |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection vers la connexion | Conforme : `302` vers `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations` | ![](captures/III_2_meslocations_anonyme.png) |
| 3 | Inscription avec ville | Utilisateur + client créés | Conforme : ville `Tunis`, rôle `Customer`, `CustomerId` renseigné, client Standard créé | ![](captures/III_3_inscription.png) ![](captures/III_3_base.png) |
| 4 | Client loue un film disponible | Location créée, film indisponible | Conforme : une ligne dans `Rentals`, `IsAvailable = 0` | ![](captures/III_4_location.png) ![](captures/III_4_base.png) |
| 5 | Même client loue le même film | Refus avec message métier | Conforme : « Ce film est déjà loué. », toujours une seule location | ![](captures/III_5_refus.png) |
| 6 | Client tente `Genre/Create` | Accès refusé | Conforme : `302` vers `/Identity/Account/AccessDenied` | ![](captures/III_6_acces_refuse.png) |
| 7 | Admin crée un genre | Succès | Conforme : genre « Policier » créé et listé | ![](captures/III_7_genre_cree.png) |
| 8 | Admin ouvre la liste des utilisateurs | E-mails et villes affichés | Conforme : tous les comptes avec e-mail et ville | ![](captures/III_8_utilisateurs.png) |

## Ce qui n'a pas marché et comment je l'ai résolu

- **Q1** : `InvalidOperationException` à la résolution de `GenericRepository<T>` (le conteneur n'a pas de `DbContext` à fournir). Résolu en laissant le repository choisir le contexte dont le modèle contient l'entité.
- **Démarrage impossible après le refactor des contrôleurs** : `Unable to resolve service for type 'IMovieRepository'`. L'enregistrement `AddScoped<IMovieRepository, MovieRepository>()` avait disparu de `Program.cs`. En Development, `ValidateOnBuild` détecte l'oubli dès le démarrage. J'ai rétabli la ligne.
- **Pages Identity** : `The default Identity UI layout requires a partial view '_LoginPartial'`. Résolu en créant `Views/Shared/_LoginPartial.cshtml`.
- **Scaffolding** : `'--userClass' cannot be used ... when using an existing DbContext`. Avec `-dc`, le générateur déduit la classe d'utilisateur du contexte. Relancé sans `--userClass`.
- **Fichier `.cs` « manquant »** : simple regroupement visuel de VS Code (`Register.cshtml.cs` sous `Register.cshtml`). Vérifié avec `Get-ChildItem`.
- **Vue `MesLocations` introuvable** (`The view 'MesLocations' was not found`) : le fichier n'était pas dans `Views/Rental/`. Recréé au bon emplacement.
- **Double location (Q10)** : l'expérience a prouvé que le film pouvait être loué deux fois ; corrigé avec `RowVersion`.
- **Lecture de la location d'un autre client (Q11)** : l'expérience a prouvé la faille IDOR ; corrigée par un contrôle de propriété dans la requête.
- **Avertissements NuGet** (`NU1901`, `NU1902`, `NU1903`) : alertes de sécurité sur des dépendances (`System.Security.Cryptography.Pkcs`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`). Les `NU1901` venaient du package de génération de code, retiré après le scaffolding. Les autres sont signalés et restent à mettre à jour vers un correctif de la même série 10.0.x.
