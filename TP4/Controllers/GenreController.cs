using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Services;
using Microsoft.AspNetCore.Authorization;


namespace tp.Controllers;
[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IGenreService _genreService;

    public GenreController(IGenreService genreService) => _genreService = genreService;

    public async Task<IActionResult> Index() =>
        View(await _genreService.GetAllAsync());

    
    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await _genreService.GetByIdAsync(id);
        return genre == null ? NotFound() : View(genre);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);

        var result = await _genreService.UpdateAsync(id, genre.Name);
        if (!result.Success) return NotFound();

        return RedirectToAction(nameof(Index));
    }

    
    [HttpGet]
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _genreService.GetByIdAsync(id);
        return genre == null ? NotFound() : View(genre);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        var result = await _genreService.DeleteAsync(id);
        if (!result.Success) TempData["GenreError"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}
