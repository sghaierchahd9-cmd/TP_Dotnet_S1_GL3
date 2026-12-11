
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp.Data;
using tp.Models;
using tp.Repositories;
namespace tp.Services;
public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer, RentalDbContext> _customers;
    private readonly IGenericRepository<MembershipType, RentalDbContext> _memberships;
    private readonly IUnitOfWork<RentalDbContext> _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IGenericRepository<Customer, RentalDbContext> customers,
                           IGenericRepository<MembershipType, RentalDbContext> memberships,
                           IUnitOfWork<RentalDbContext> uow,
                           UserManager<ApplicationUser> userManager,
                           ILogger<CustomerService> logger)
    {
        _customers = customers; _memberships = memberships; _uow = uow;
        _userManager = userManager; _logger = logger;
    }

    public async Task<int?> EnsureCustomerAsync(ApplicationUser user)
    {
        try
        {
           
            if (user.CustomerId is int id && await _customers.Query().AnyAsync(c => c.Id == id))
                return id;

            // 2. Customer déjà créé lors d'une tentative précédente : on le retrouve par e-mail
            var email = user.Email!;
            var customer = await _customers.Query().FirstOrDefaultAsync(c => c.Email == email);

            if (customer == null)
            {
                var standard = await _memberships.Query().FirstAsync(m => m.Name == "Standard");
                customer = new Customer
                {
                    Name = email.Length > 100 ? email[..100] : email,
                    Email = email,
                    MembershipTypeId = standard.Id
                };
                await _customers.AddAsync(customer);
                await _uow.SaveChangesAsync();
            }

            
            user.CustomerId = customer.Id;
            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                _logger.LogWarning("Lien CustomerId non enregistré pour {Email}", email);
                return null;
            }
            return customer.Id;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Création du Customer impossible pour {Email}", user.Email);
            return null;
        }
    }
}