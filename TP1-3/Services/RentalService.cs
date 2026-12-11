using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;

namespace tp.Services;

public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<(bool Success, string? Error)> RentAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie == null) return (false, "Film introuvable.");
        if (!movie.IsAvailable) return (false, "Ce film est déjà loué.");

        var customerExists = await _rental.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists) return (false, "Client introuvable.");

        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "Le film a été modifié pendant la location. Veuillez réessayer.");
        }

        _rental.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await _rental.SaveChangesAsync();
            return (true, null);
        }
        catch (DbUpdateException ex)
        {
            movie.IsAvailable = true;
            await _catalog.SaveChangesAsync();
            return (false, $"La location n'a pas pu être enregistrée : {ex.InnerException?.Message ?? ex.Message}");
        }
    }
}
