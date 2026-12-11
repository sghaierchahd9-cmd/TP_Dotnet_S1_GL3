


using tp.Models;
using tp.ViewModels;

namespace tp.Services;

public interface IMovieService
{
    // I.4
    Task<List<Movie>> GetMoviesOfChosenGenreAsync(Guid genreId);                      // 1
    Task<List<Movie>> GetAllOrderedAsync();                                           // 2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId);                                // 3
    Task<PagedResult<Movie>> GetAvailableByGenreAsync(
        Guid genreId, string? sortOrder, int page, int pageSize);                     // 4
    Task<List<Movie>> GetAvailableByGenreBadAsync(Guid genreId, int page, int pageSize); // 4 (version bad)
    Task<PagedResult<Movie>> GetPagedAsync(string sortOrder, int page, int pageSize);

    // I.5
    Task<List<MovieListItemVm>> GetMovieListAsync();                                  // 5
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();                             // 6
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);  // 7
    Task<bool> CanDeleteGenreAsync(Guid genreId);                                     // 8

    // CRUD + détails
    Task<Movie?> GetByIdAsync(int id);
    Task<MovieDetailsViewModel?> GetDetailsAsync(int id);
    Task CreateAsync(Movie movie);
    Task<ServiceResult> UpdateAsync(int id, string name, Guid? genreId);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult> AddReviewAsync(int movieId, MovieReview review);
}
