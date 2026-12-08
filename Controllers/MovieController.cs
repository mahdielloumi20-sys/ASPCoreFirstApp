using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc;
using ASPCoreFirstApp.Models.VM;
using ASPCoreFirstApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.Models.VM;
using MongoDB.Driver;


namespace AspCoreFirstApp2526.Controllers
{
    [Route("[controller]")]
    public class MovieController : Controller
    {
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            pageSize = Math.Clamp(pageSize, 1, 50);

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"]    = sortOrder == "id"    ? "id_desc"    : "id";
            ViewData["NameSort"]  = sortOrder == "name"  ? "name_desc"  : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";

            var query = _db.Movies.Include(m => m.Genre).AsNoTracking();

            query = sortOrder switch
            {
                "id_desc"    => query.OrderByDescending(m => m.Id),
                "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
                "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
                "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
        _            => query.OrderBy(m => m.Id)
            };

            var movies = await PaginatedList<Movie>.CreateAsync(query, page, pageSize);
            return View(movies);
        }
        // GET: /Movie/Edit/5
        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.Movies.AsNoTracking()
                                        .FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null)
                return NotFound();

            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        // POST: /Movie/Edit/5
        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Name,GenreId")] Movie movie)
        {
            movie.Id = id;

            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            var existing = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id);
            if (existing is null)
                return NotFound();

            existing.Name = movie.Name;
            existing.GenreId = movie.GenreId;

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int? month, int year)
        {
            return Content($"Films sortis en {month}/{year}");
        }

        private static readonly List<Customer> _customers = new()
        {
            new Customer { Id = 1, Name = "Alice" },
            new Customer { Id = 2, Name = "Bob" },
            new Customer { Id = 3, Name = "Chaima" }
        };

                private readonly ApplicationDbContext _db;
        private readonly RentalDbContext _rentalDb;
        private readonly IRentalService _rentalService;
        private readonly IMongoCollection<Review> _reviews;

        public MovieController(ApplicationDbContext db, RentalDbContext rentalDb,
                               IRentalService rentalService, IMongoDatabase mongo)
        {
            _db = db;
            _rentalDb = rentalDb;
            _rentalService = rentalService;
            _reviews = mongo.GetCollection<Review>("reviews");
        }

         // GET: /Movie/MovieCustomers
        [HttpGet("MovieCustomers")]
        public IActionResult MovieCustomers()
        {
            var viewModel = new MovieCustomerViewModel
            {
                Movie = new Movie { Id = 1, Name = "Movie 1" },
                Customers = _customers
            };
            return View(viewModel);
        }

        // GET: /Movie/CustomerDetails/2
        [HttpGet("CustomerDetails/{id:int}")]
        public IActionResult CustomerDetails(int id)
        {
            var customer = _customers.FirstOrDefault(c => c.Id == id);

            if (customer is null)
                return Content("Client introuvable");

            return Content(customer.Name);
        }

                // GET: /Movie/Details/2
        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            // 1. SQL Server : le film
            var movie = await _db.Movies.AsNoTracking()
                                        .FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null)
                return NotFound();

            // 2. MongoDB : les avis, du plus récent au plus ancien
            var reviews = await _reviews.Find(r => r.MovieId == id)
                                        .SortByDescending(r => r.CreatedAt)
                                        .ToListAsync();

            // 3. MongoDB : la moyenne, calculée côté serveur
            var stats = await _reviews.Aggregate()
                                      .Match(r => r.MovieId == id)
                                      .Group(r => r.MovieId, g => new { Avg = g.Average(r => r.Rating) })
                                      .FirstOrDefaultAsync();

            // Liste des clients pour la location (étape 17)
            var customers = await _rentalDb.Customers.AsNoTracking()
                                           .OrderBy(c => c.Name)
                                           .ToListAsync();
            ViewBag.Customers = new SelectList(customers, "Id", "Name");

            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                Reviews = reviews,
                AverageRating = stats?.Avg
            };
            return View(vm);
        }
        // POST: /Movie/Rent/2
        [HttpPost("Rent/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            var result = await _rentalService.RentAsync(id, customerId);

            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Success"] = "Film loué avec succès.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Movie/AddReview/2
        [HttpPost("AddReview/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, int rating, string? comment, string? tags)
        {
            if (!await _db.Movies.AnyAsync(m => m.Id == id))
                return NotFound();

            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "La note doit être comprise entre 1 et 5.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var review = new Review
            {
                MovieId = id,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                Tags = (tags ?? "")
                       .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .ToList()
            };

            await _reviews.InsertOneAsync(review);

            TempData["Success"] = "Merci, votre avis a été enregistré.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Movie/Create
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        // POST: /Movie/Create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

             movie.IsAvailable = true;
            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

                private async Task LoadGenresAsync(Guid? selectedId = null)
        {
            var genres = await _db.Genres.AsNoTracking()
                                 .OrderBy(g => g.Name)
                                 .ToListAsync();
            ViewBag.Genres = new SelectList(genres, "Id", "Name", selectedId);
        }

        // GET: /Movie/Delete/5
        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _db.Movies.Include(m => m.Genre)
                                .AsNoTracking()
                                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null)
                return NotFound();

            return View(movie);
        }

        // POST: /Movie/Delete/5
        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.Movies.FindAsync(id);
            if (movie is not null)
            {
                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}