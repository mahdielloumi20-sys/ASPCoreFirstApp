using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace AspCoreFirstApp2526.Controllers
{
    [Route("[controller]")]
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IGenreService _genres;
        private readonly ICustomerService _customersService;
        private readonly IReviewService _reviews;
        private readonly IRentalService _rentalService;

        public MovieController(IMovieService movies, IGenreService genres,
                               ICustomerService customersService, IReviewService reviews,
                               IRentalService rentalService)
        {
            _movies = movies;
            _genres = genres;
            _customersService = customersService;
            _reviews = reviews;
            _rentalService = rentalService;
        }
        [AllowAnonymous]
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"]    = sortOrder == "id"    ? "id_desc"    : "id";
            ViewData["NameSort"]  = sortOrder == "name"  ? "name_desc"  : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";

            var movies = await _movies.GetPagedAsync(sortOrder, page, pageSize);
            return View(movies);
        }

        // GET: /Movie/Edit/5
        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null)
                return NotFound();

            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        // POST: /Movie/Edit/5
        [Authorize(Roles = AppRoles.Admin)]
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

            if (!await _movies.UpdateAsync(id, movie.Name, movie.GenreId))
                return NotFound();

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
        [AllowAnonymous]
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
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null)
                return NotFound();

            var summary = await _reviews.GetSummaryAsync(id);

            var customers = await _customersService.GetAllAsync();
            ViewBag.Customers = new SelectList(customers, "Id", "Name");

            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                Reviews = summary.Reviews.ToList(),
                AverageRating = summary.AverageRating
            };
            return View(vm);
        }

        // POST: /Movie/Rent/2
        [Authorize]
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
            var result = await _reviews.AddAsync(id, rating, comment, tags);

            if (result.IsNotFound)
                return NotFound();

            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Success"] = "Merci, votre avis a été enregistré.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Movie/Create
        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        // POST: /Movie/Create
        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            await _movies.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadGenresAsync(Guid? selectedId = null)
        {
            var genres = await _genres.GetAllOrderedAsync();
            ViewBag.Genres = new SelectList(genres, "Id", "Name", selectedId);
        }

        // GET: /Movie/Delete/5
        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _movies.GetWithGenreAsync(id);
            if (movie is null)
                return NotFound();

            return View(movie);
        }

        // POST: /Movie/Delete/5
        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _movies.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}