
using MongoDB.Driver;
using tp.Models;
namespace tp.Repositories;
public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieIdAsync(int movieId);
    Task AddAsync(MovieReview review);
    Task<double> GetAverageRatingAsync(int movieId);
}

