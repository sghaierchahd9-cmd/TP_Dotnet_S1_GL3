
using tp.Models;
using tp.ViewModels;
namespace tp.Services;

public interface IRentalService
{
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);        
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);  
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);             
    Task<List<Movie>> GetNeverRentedMoviesAsync();                                
    Task<double> GetAverageRentalsPerCustomerAsync();          
    Task<ServiceResult> RentAsync(int customerId, int movieId);    
    Task<ServiceResult> ReturnAsync(int customerId, int rentalId);
    Task<RentalHistoryItemVm?> GetDetailsAsync(int rentalId); 
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int customerId, int rentalId);
              
}