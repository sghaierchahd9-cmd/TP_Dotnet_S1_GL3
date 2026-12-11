using Microsoft.AspNetCore.Mvc;
using tp.Models;
using tp.Data;
using Microsoft.EntityFrameworkCore;
using tp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace tp.Controllers
{
    public class CustomerController : Controller
    {
        private RentalDbContext _context;
        public CustomerController(RentalDbContext context)
        {
            _context = context;
        }
        // GET: CustomerController
        public async Task<ActionResult> Index()
        {   
            //avec AsNoTracking() 
            var customers = _context.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name) ;
            //sans AsNoTracking()
            var customers2 = _context.Customers
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name) ;
                //avec select 

            var customerSelect =_context.Customers
            .OrderBy(c => c.Name)
            .Select(c=> new CustomerItemViewModel
            { id = c.Id,
            Name = c.Name,
            Email = c.Email,
            MemberShipName = c.MembershipType!.Name,
            DiscountPercent = c.MembershipType.DiscountPercent
                
            });
               
            Console.WriteLine(" avec AsNoTracking() " + customers.ToQueryString());
            Console.WriteLine(" sans AsNoTracking() " + customers2.ToQueryString());
            Console.WriteLine(" avec select " + customerSelect.ToQueryString());
            return View(await customers.ToListAsync());
            
        }
        [HttpGet]
        public IActionResult Create()
{
 LoadMemberships();
 return View();
}
[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Create(Customer c)
{
 if (!ModelState.IsValid)
 {
 ViewBag.Memberships = _context.MembershipTypes.AsNoTracking() .Select(m => new SelectListItem
{ Text = m.Name, Value = m.Id.ToString() }) .ToList();
 ViewBag.Errors = ModelState.Values
     .SelectMany(v => v.Errors)
     .Select(e => e.ErrorMessage)
     .ToList();
 return View(c);
 }
 _context.Customers.Add(c);
 _context.SaveChanges();
 return RedirectToAction(nameof(Index));
}
private void LoadMemberships()
{
 ViewBag.Memberships = _context.MembershipTypes
 .AsNoTracking()
 .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
 .ToList();
}

    }
}
