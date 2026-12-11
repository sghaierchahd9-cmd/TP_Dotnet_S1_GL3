using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Repositories;
using tp.ViewModels;

namespace tp.Services;

public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental, RentalDbContext> _rentals;
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IMovieRepository _movies;  
     private readonly IUnitOfWork<RentalDbContext> _rentalUow;
private readonly IUnitOfWork<CatalogueDbContext> _catalogUow;                    // autre base (catalogue)

    public RentalService(IGenericRepository<Rental, RentalDbContext> rentals,
                     IGenericRepository<Customer, RentalDbContext> customers,
                     IMovieRepository movies,
                     IUnitOfWork<RentalDbContext> rentalUow,
                     IUnitOfWork<CatalogueDbContext> catalogUow)
{
    _rentals = rentals; _customers = customers; _movies = movies;
    _rentalUow = rentalUow; _catalogUow = catalogUow;
}

    // I6
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        // Requête 1 (base Rental)
        var rows = await _rentals.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Select(r => new RentalRow(r.Id, r.MovieId, r.RentedAt,r.ReturnedAt))
            .ToListAsync();

        return await AttachTitlesAsync(rows);
    }

    // I9
    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
    {
        var rows = await _rentals.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(Math.Clamp(n, 1, 100))
            .Select(r => new RentalRow(r.Id, r.MovieId, r.RentedAt, r.ReturnedAt))
            .ToListAsync();

        return await AttachTitlesAsync(rows);
    }

    // I10
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        
        var counts = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync();

        //  les titres
        var ids = counts.Select(c => c.MovieId).ToList();
        var titles = await _movies.Query()
            .AsNoTracking()
            .Where(m => ids.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return counts
            .Select(c => new MostRentedMovieVm(c.MovieId,
                titles.GetValueOrDefault(c.MovieId, "(film supprimé)"), c.Count))
            .ToList();
    }

    // I11
    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        // ids 
        var rentedIds = await _rentals.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

       
        return await _movies.Query()
            .Include(m => m.Genre)
            .AsNoTracking()
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .ToListAsync();
    }

    // I12 : Average + Count
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        // (double?) : AverageAsync lève une exception sur une séquence vide d'int
        var avg = await _customers.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync();

        return avg ?? 0;
    }

    // I13 
    private async Task<List<RentalHistoryItemVm>> AttachTitlesAsync(List<RentalRow> rows)
    {
        if (rows.Count == 0) return new();

        var ids = rows.Select(r => r.MovieId).Distinct().ToList();

        
        var titles = await _movies.Query()
            .AsNoTracking()
            .Where(m => ids.Contains(m.Id))                    
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rows
            .Select(r => new RentalHistoryItemVm(r.Id, r.MovieId,
                titles.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.RentedAt, r.ReturnedAt))
            .ToList();
    }
  public async Task<ServiceResult> RentAsync(int customerId, int movieId)
{
    var movie = await _movies.GetByIdAsync(movieId);
    if (movie is null) return ServiceResult.Fail("Film introuvable.");
    if (!movie.IsAvailable) return ServiceResult.Fail("Ce film est déjà loué."); // scénario III-5

    // 1) on réserve le film d'abord (base catalogue)
    movie.IsAvailable = false;
    _movies.Update(movie);
    await _catalogUow.SaveChangesAsync();

    try
    {
        
        await _rentals.AddAsync(new Rental
        {
            CustomerId = customerId,
            MovieId = movieId,
            RentedAt = DateTime.UtcNow
        });
        await _rentalUow.SaveChangesAsync();
    }
    catch
    {
        // compensation : on libère le film
        movie.IsAvailable = true;
        _movies.Update(movie);
        await _catalogUow.SaveChangesAsync();
        throw;
    }

    return ServiceResult.Ok();
}
public async Task<ServiceResult> ReturnAsync(int customerId, int rentalId)
{
    var rental = await _rentals.Query()
        .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == customerId);

    if (rental is null) return ServiceResult.Fail("Location introuvable.");
    if (rental.ReturnedAt is not null) return ServiceResult.Fail("Ce film a déjà été rendu.");

    
    rental.ReturnedAt = DateTime.UtcNow;
    await _rentalUow.SaveChangesAsync();

    var movie = await _movies.GetByIdAsync(rental.MovieId);
    if (movie is not null)
    {
        movie.IsAvailable = true;
        _movies.Update(movie);
        await _catalogUow.SaveChangesAsync();
    }
    return ServiceResult.Ok();
}
public async Task<RentalHistoryItemVm?> GetDetailsAsync(int rentalId)
{
    var rows = await _rentals.Query()
        .AsNoTracking()
        .Where(r => r.Id == rentalId)                
        .Select(r => new RentalRow(r.Id, r.MovieId, r.RentedAt, r.ReturnedAt))
        .ToListAsync();

    return (await AttachTitlesAsync(rows)).FirstOrDefault();
}
public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int customerId, int rentalId)
{
    var rows = await _rentals.Query()
        .AsNoTracking()
        .Where(r => r.Id == rentalId && r.CustomerId == customerId)   // ← la correction
        .Select(r => new RentalRow(r.Id, r.MovieId, r.RentedAt, r.ReturnedAt))
        .ToListAsync();

    return (await AttachTitlesAsync(rows)).FirstOrDefault();
}
private sealed record RentalRow(int Id, int MovieId, DateTime RentedAt, DateTime? ReturnedAt);}
