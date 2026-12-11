
using MongoDB.Driver;
using tp.Models;    
namespace tp.Repositories;


public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public ReviewRepository(IMongoDatabase database) =>
        _reviews = database.GetCollection<MovieReview>("reviews");

    public async Task<List<MovieReview>> GetByMovieIdAsync(int movieId) =>
        await _reviews.Find(r => r.MovieId == movieId).ToListAsync();

    public Task AddAsync(MovieReview review) => _reviews.InsertOneAsync(review);

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var ratings = await _reviews.Find(r => r.MovieId == movieId)
                                    .Project(r => r.Rating)
                                    .ToListAsync();
        return ratings.Count == 0 ? 0 : ratings.Average();
    }
}