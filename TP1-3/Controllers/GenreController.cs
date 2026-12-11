using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

namespace tp.Controllers
{
    public class GenreController : Controller
    {   private readonly ApplicationDbContext _db;
        // GET: GenreController
      
         public GenreController(ApplicationDbContext db)
        {
            _db = db;
        }
          public async Task<IActionResult> Index()
        {
            return View(await _db.Genres.AsNoTracking().ToListAsync());
        }
        public IActionResult Create() => View();
      [HttpPost]
      [ValidateAntiForgeryToken]
       public async Task<IActionResult> Create([Bind("Name")] Genre genre)
       {
           if (!ModelState.IsValid) return View(genre);
           _db.Genres.Add(genre);
           await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        

    }
    }

}
