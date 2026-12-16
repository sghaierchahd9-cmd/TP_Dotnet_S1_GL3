using Microsoft.EntityFrameworkCore;
using tp.Models;
using tp.Data;
namespace tp.Repositories;


public interface IMovieRepository : IGenericRepository<Movie, CatalogueDbContext>
{
    Task<List<Movie>> GetByGenreAsync(Guid genreId);   
    Task<List<Movie>> GetAvailableAsync();
}