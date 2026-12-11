using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Services;
using tp.ViewModels;
using Microsoft.AspNetCore.Authorization;
namespace tp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;

    public MovieController(IMovieService movieService, IGenreService genreService)
    {
        _movieService = movieService;
        _genreService = genreService;
    }

   [AllowAnonymous]
    public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 2)
    {
        var result = await _movieService.GetPagedAsync(sortOrder, page, pageSize);

        return View(new ViewIndexModel
        {
            Movies = result.Items,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalCount = result.TotalCount,
            SortOrder = sortOrder
        });
    }
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _movieService.GetDetailsAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

   
    [Authorize(Roles = "Admin")] [HttpGet]
    public async Task<IActionResult> Create() =>
        View(await NewFormAsync(new Movie()));

    [Authorize(Roles = "Admin")] [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovieGenreViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.Genres = await _genreService.GetAllAsync();
            return View(vm);
        }

        await _movieService.CreateAsync(vm.Movie);
        return RedirectToAction(nameof(Index));
    }

    // edit

     [Authorize(Roles = "Admin")] [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        return movie == null ? NotFound() : View(await NewFormAsync(movie));
    }

    [Authorize(Roles = "Admin")] [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,GenreId", Prefix = "Movie")] Movie model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _movieService.UpdateAsync(id, model.Name, model.GenreId);
            if (result.Success) return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", result.Error!);
        }

        return View(await NewFormAsync(model));
    }

    // delete
    [Authorize(Roles = "Admin")] [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        return movie == null ? NotFound() : View(movie);
    }

    [Authorize(Roles = "Admin")] [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    // les avis
    [Authorize] [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id,
        [Bind(Prefix = "NewReview")] MovieReview review)
    {
        var result = await _movieService.AddReviewAsync(id, review);

        if (result.Success) TempData["ReviewSuccess"] = "Votre avis a été ajouté.";
        else TempData["ReviewError"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    
    private async Task<MovieGenreViewModel> NewFormAsync(Movie movie) =>
        new() { Movie = movie, Genres = await _genreService.GetAllAsync() };
}