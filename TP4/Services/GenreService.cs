using Microsoft.EntityFrameworkCore;
using tp.Models;
using tp.Data;
using tp.Repositories;
using tp.ViewModels;
namespace tp.Services;
public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre, CatalogueDbContext> _genres;
    private readonly IUnitOfWork<CatalogueDbContext> _uow;
    private readonly IMovieService _movieService;      // pour CanDeleteGenreAsync (n°8)

    public GenreService(IGenericRepository<Genre, CatalogueDbContext> genres,
                        IUnitOfWork<CatalogueDbContext> uow,
                        IMovieService movieService)
    {
        _genres = genres;
        _uow = uow;
        _movieService = movieService;
    }

    public async Task<List<Genre>> GetAllAsync() =>
        await _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public async Task<Genre?> GetByIdAsync(Guid id) =>
        await _genres.Query().AsNoTracking().FirstOrDefaultAsync(g => g.Id == id);

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, string name)
    {
        var genre = await _genres.GetByIdAsync(id);          // FindAsync : entité suivie
        if (genre == null) return ServiceResult.Fail("Genre introuvable.");

        genre.Name = name;
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(Guid id)
    {
        var genre = await _genres.GetByIdAsync(id);
        if (genre == null) return ServiceResult.Ok();         // déjà supprimé

        if (!await _movieService.CanDeleteGenreAsync(id))
            return ServiceResult.Fail("Impossible de supprimer : ce genre contient encore des films.");

        _genres.Remove(genre);
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}