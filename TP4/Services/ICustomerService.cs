using tp.Models;
namespace tp.Services;
public interface ICustomerService
{
    
    Task<int?> EnsureCustomerAsync(ApplicationUser user);
}