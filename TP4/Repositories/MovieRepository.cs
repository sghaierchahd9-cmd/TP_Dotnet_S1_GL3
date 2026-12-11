using Microsoft.EntityFrameworkCore;
using tp.Models;
using tp.Data;
namespace tp.Repositories;

public class MovieRepository : GenericRepository<Movie, CatalogueDbContext>, IMovieRepository
{
    public MovieRepository(CatalogueDbContext context) : base(context) { }

    public async Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        await _context.Movies
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<Movie>> GetAvailableAsync() =>
        await _context.Movies
            .Include(m => m.Genre)          // eager loading demandé par le sujet
            .Where(m => m.IsAvailable)
            .AsNoTracking()
            .ToListAsync();
}