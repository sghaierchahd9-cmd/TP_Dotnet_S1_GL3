using Microsoft.AspNetCore.Mvc;
using tp.Data;
using tp.Models;
using tp.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp.Services;
namespace tp.Controllers

{
    public class MovieController : Controller
    {     private readonly ApplicationDbContext _db;
        private readonly RentalDbContext _rentalDb;
        private readonly RentalService _rentalService;
        private readonly MongoReviewService _reviewService;
        public MovieController(ApplicationDbContext db, RentalDbContext rentalDb,
            RentalService rentalService, MongoReviewService reviewService)
        {
            _db = db;
            _rentalDb = rentalDb;
            _rentalService = rentalService;
            _reviewService = reviewService;
        }
        private  async Task<List<Movie>> getMovies()
        {
            return await _db.Movies.Include(m => m.Genre).ToListAsync();
        }
        
        // GET: MovieConroller
       public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 2)
{
    // Sécurise les paramètres venant de l'URL
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    var query = _db.Movies.Include(m => m.Genre).AsNoTracking();

    // 1. Tri (liste blanche : on n'utilise jamais le texte de l'URL directement)
    query = sortOrder switch
    {
        "id_desc"    => query.OrderByDescending(m => m.Id),
        "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
        "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
        "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
        "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
        _            => query.OrderBy(m => m.Id)
    };

    // 2. Nombre total (avant Skip/Take)
    int total = await query.CountAsync();

    // 3. Ramène la page dans les bornes si elle dépasse
    int totalPages = (int)Math.Ceiling(total / (double)pageSize);
    page = Math.Min(page, Math.Max(totalPages, 1));

    // 4. Pagination
    var movies = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return View(new ViewIndexModel
    {
        Movies = movies,
        Page = page,
        PageSize = pageSize,
        TotalCount = total,
        SortOrder = sortOrder
    });
}
        [HttpGet]
        public async Task<ActionResult> Create()
        {    
            MovieGenreViewModel viewModel = new MovieGenreViewModel();
            viewModel.Genres = await  _db.Genres.AsNoTracking().ToListAsync();

            return View(viewModel);
        }
    
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(MovieGenreViewModel viewModel)
        {
            viewModel.Genres = await  _db.Genres.AsNoTracking().ToListAsync();
            if (!ModelState.IsValid) return View(viewModel);
            viewModel.Movie.IsAvailable = true;
            _db.Movies.Add(viewModel.Movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));


    }

public async Task<IActionResult> Details(int id)
{
    var movie = await _db.Movies
        .Include(m => m.Genre)
        .AsNoTracking()
        .FirstOrDefaultAsync(m => m.Id == id);
    if (movie == null) return NotFound();

    List<MovieReview> reviews = new();
    double average = 0;
    try
    {
        reviews = await _reviewService.GetByMovieAsync(id);
        average = await _reviewService.GetAverageRatingAsync(id);
    }
    catch (MongoDB.Driver.MongoException)
    {
        TempData["MongoError"] = "MongoDB est indisponible : les avis ne peuvent pas être chargés.";
    }

    var customers = await _rentalDb.Customers
        .AsNoTracking()
        .OrderBy(c => c.Name)
        .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
        .ToListAsync();

    return View(new MovieDetailsViewModel
    {
        Movie = movie,
        Reviews = reviews,
        AverageRating = average,
        Customers = customers
    });
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Rent(int id, int customerId)
{
    var result = await _rentalService.RentAsync(id, customerId);
    if (!result.Success)
    {
        TempData["RentError"] = result.Error;
    }
    else
    {
        TempData["RentSuccess"] = "Le film a été loué avec succès.";
    }
    return RedirectToAction(nameof(Details), new { id });
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AddReview(int id,
    [Bind(Prefix = "NewReview")] MovieReview review)
{
    if (review.Rating < 1 || review.Rating > 5)
    {
        TempData["ReviewError"] = "La note doit être comprise entre 1 et 5.";
        return RedirectToAction(nameof(Details), new { id });
    }

    review.MovieId = id;
    try
    {
        await _reviewService.InsertAsync(review);
        TempData["ReviewSuccess"] = "Votre avis a été ajouté.";
    }
    catch (MongoDB.Driver.MongoException)
    {
        TempData["ReviewError"] = "Impossible d'ajouter l'avis : MongoDB est indisponible.";
    }
    return RedirectToAction(nameof(Details), new { id });
}
    // GET: /Movie/Edit/3
public async Task<IActionResult> Edit(int id)
{
    var movie = await _db.Movies.FindAsync(id);
    if (movie == null) return NotFound();

    return View(new MovieGenreViewModel
    {
        Movie = movie,
        Genres = await _db.Genres.AsNoTracking().ToListAsync()
    });
}

// POST: /Movie/Edit/3
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id,
    [Bind("Id,Name,GenreId", Prefix = "Movie")] Movie model)
{
    if (id != model.Id) return NotFound();

    if (!ModelState.IsValid)
    {
        return View(new MovieGenreViewModel
        {
            Movie = model,
            Genres = await _db.Genres.AsNoTracking().ToListAsync()
        });
    }

    var movie = await _db.Movies.FindAsync(id);
    if (movie == null) return NotFound();

    movie.Name = model.Name;
    movie.GenreId = model.GenreId;
    // IsAvailable n'est pas touché : EF garde la valeur lue en base

    try
    {
        await _db.SaveChangesAsync();
    }
    catch (DbUpdateConcurrencyException)
    {
        ModelState.AddModelError("", "Ce film a été modifié ou supprimé entre-temps. Recharge la page.");
        return View(new MovieGenreViewModel
        {
            Movie = model,
            Genres = await _db.Genres.AsNoTracking().ToListAsync()
        });
    }

    return RedirectToAction(nameof(Index));
}
// GET: /Movie/Delete/3 
public async Task<IActionResult> Delete(int id)
{
    var movie = await _db.Movies
        .Include(m => m.Genre)
        .AsNoTracking()
        .FirstOrDefaultAsync(m => m.Id == id);

    if (movie == null) return NotFound();
    return View(movie);
}

// POST: /Movie/Delete/3
[HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteConfirmed(int id)
{
    var movie = await _db.Movies.FindAsync(id);
    if (movie != null)
    {
        _db.Movies.Remove(movie);
        await _db.SaveChangesAsync();
    }
    return RedirectToAction(nameof(Index));
}
    }
}
