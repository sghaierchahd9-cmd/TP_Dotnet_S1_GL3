


using Microsoft.EntityFrameworkCore;
using tp.Models;
using tp.Repositories;
using tp.Data;
using tp.ViewModels;
namespace tp.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
private readonly IGenericRepository<Genre, CatalogueDbContext> _genres;
private readonly IReviewRepository _reviews;
private readonly IUnitOfWork<CatalogueDbContext> _uow;
private readonly ILogger<MovieService> _logger;

public MovieService(IMovieRepository movies,
                    IGenericRepository<Genre, CatalogueDbContext> genres,
                    IReviewRepository reviews,
                    IUnitOfWork<CatalogueDbContext> uow,
                    ILogger<MovieService> logger)
{
    _movies = movies;
    _genres = genres;
    _reviews = reviews;
    _uow = uow;
    _logger = logger;
}
    public async Task<List<Movie>> GetMoviesOfChosenGenreAsync(Guid genreId) =>
        await _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<Movie>> GetAllOrderedAsync() =>
        await _movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId) =>
        await _movies.GetByGenreAsync(genreId);   // déjà écrit dans le repository

    public async Task<PagedResult<Movie>> GetAvailableByGenreAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
    {
        var query = _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId)
            .AsNoTracking();

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            _           => query.OrderBy(m => m.Name)
        };

        var total = await query.CountAsync();   

        var pageQuery = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize);

        _logger.LogInformation("SQL requête n°4 :\n{Sql}", pageQuery.ToQueryString());

        var items = await pageQuery.ToListAsync();  
        return new PagedResult<Movie>(items, page, pageSize, total);
    }
    
public async Task<PagedResult<Movie>> GetPagedAsync(string sortOrder, int page, int pageSize)
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);

    var query = _movies.Query()
        .Include(m => m.Genre)
        .AsNoTracking();

    query = sortOrder switch
    {
        "id_desc"    => query.OrderByDescending(m => m.Id),
        "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
        "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
        "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
        "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
        _            => query.OrderBy(m => m.Id)
    };

    int total = await query.CountAsync();                       

    int totalPages = Math.Max((int)Math.Ceiling(total / (double)pageSize), 1);
    page = Math.Min(page, totalPages);                          

    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();                                       

    return new PagedResult<Movie>(items, page, pageSize, total);
}

public async Task<List<Movie>> GetAvailableByGenreBadAsync(Guid genreId, int page, int pageSize)
{
    var all = await _movies.Query()
        .Include(m => m.Genre)
        .ToListAsync();                     

    return all                               
        .Where(m => m.IsAvailable && m.GenreId == genreId)
        .OrderBy(m => m.Name)
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToList();
}
// I.5 from 5 to  8
//5
public async Task<List<MovieListItemVm>> GetMovieListAsync() =>
    await _movies.Query()
        .OrderBy(m => m.Name)
        .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
        .ToListAsync();


//6
public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
{
    var counts = await 
  _movies.Query()
  .GroupBy(m => m.GenreId)
  .Select(g => new { GenreId = g.Key, Count = g.Count() })
  .ToDictionaryAsync(x => x.GenreId, x => x.Count);

    var genres = await _genres.Query()
        .AsNoTracking()
        .Select(g => new { g.Id, g.Name })
        .ToListAsync();

    return genres
        .Select(g => new GenreCountVm(g.Name, counts.GetValueOrDefault(g.Id, 0)))
        .OrderByDescending(x => x.MovieCount)
        .ThenBy(x => x.GenreName)
        .ToList();
}
//7
public async Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
{
    var query = _movies.Query()
        .Include(m => m.Genre)
        .AsNoTracking();                      

    if (!string.IsNullOrWhiteSpace(keyword))
    {
        var k = keyword.Trim().ToLower();
        query = query.Where(m => m.Name.ToLower().Contains(k));
    }

    if (genreId.HasValue)
        query = query.Where(m => m.GenreId == genreId.Value);

    if (onlyAvailable)
        query = query.Where(m => m.IsAvailable);

    return await query.OrderBy(m => m.Name).ToListAsync();   
}
//8
public async Task<bool> CanDeleteGenreAsync(Guid genreId) =>
    !await _movies.Query().AnyAsync(m => m.GenreId == genreId);

// ---------- CRUD ----------
public async Task<Movie?> GetByIdAsync(int id) =>
    await _movies.Query()
        .Include(m => m.Genre)
        .AsNoTracking()
        .FirstOrDefaultAsync(m => m.Id == id);

public async Task CreateAsync(Movie movie)
{
    movie.IsAvailable = true;                      // règle métier : non saisi par l'utilisateur
    await _movies.AddAsync(movie);
    await _uow.SaveChangesAsync();
}

public async Task<ServiceResult> UpdateAsync(int id, string name, Guid? genreId)
{
    var movie = await _movies.GetByIdAsync(id);    // entité suivie (FindAsync)
    if (movie == null) return ServiceResult.Fail("Film introuvable.");

    movie.Name = name;
    movie.GenreId = genreId;                       // IsAvailable n'est pas touché

    try
    {
        await _uow.SaveChangesAsync();
        return ServiceResult.Ok();
    }
    catch (DbUpdateConcurrencyException)
    {
        return ServiceResult.Fail("Ce film a été modifié ou supprimé entre-temps. Recharge la page.");
    }
}

public async Task<ServiceResult> DeleteAsync(int id)
{
    var movie = await _movies.GetByIdAsync(id);
    if (movie == null) return ServiceResult.Ok();  // déjà supprimé
    _movies.Remove(movie);
    await _uow.SaveChangesAsync();
    return ServiceResult.Ok();
}

// Détails 
public async Task<MovieDetailsViewModel?> GetDetailsAsync(int id)
{
    var movie = await GetByIdAsync(id);
    if (movie == null) return null;

    var reviews = new List<MovieReview>();
    double average = 0;
    bool reviewsAvailable = true;
    try
    {
        reviews = await _reviews.GetByMovieIdAsync(id);
        average = await _reviews.GetAverageRatingAsync(id);
    }
    catch (MongoDB.Driver.MongoException ex)
    {
        _logger.LogWarning(ex, "MongoDB indisponible pour le film {MovieId}", id);
        reviewsAvailable = false;
    }

    return new MovieDetailsViewModel
    {
        Movie = movie,
        Reviews = reviews,
        AverageRating = average,
        ReviewsAvailable = reviewsAvailable
    };
}

public async Task<ServiceResult> AddReviewAsync(int movieId, MovieReview review)
{
    if (review.Rating < 1 || review.Rating > 5)
        return ServiceResult.Fail("La note doit être comprise entre 1 et 5.");

    review.MovieId = movieId;
    try
    {
        await _reviews.AddAsync(review);
        return ServiceResult.Ok();
    }
    catch (MongoDB.Driver.MongoException)
    {
        return ServiceResult.Fail("Impossible d'ajouter l'avis : MongoDB est indisponible.");
    }
}

}