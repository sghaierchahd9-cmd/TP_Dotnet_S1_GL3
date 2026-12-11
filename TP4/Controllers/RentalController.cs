using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using tp.Models;
using tp.Services;
using tp.ViewModels;

namespace tp.Controllers;
[Authorize]
    public class RentalController : Controller
    {
        private readonly IRentalService _rentalService;
        private readonly ICustomerService _customerService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentalService, ICustomerService customerService, UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _customerService = customerService;
        _userManager = userManager;
    }

    [HttpPost, ValidateAntiForgeryToken]
   public async Task<IActionResult> Louer(int id)
{
    var user = await _userManager.GetUserAsync(User);
    if (user is null) return Challenge();

    // création paresseuse du Customer à la première location (Q8)
    var customerId = await _customerService.EnsureCustomerAsync(user);
    if (customerId is null)
    {
        TempData["RentalError"] = "Impossible de préparer votre compte client. Réessayez plus tard.";
        return RedirectToAction(nameof(MesLocations));
    }

    var result = await _rentalService.RentAsync(customerId.Value, id);

    if (result.Success) TempData["RentalSuccess"] = "Location enregistrée.";
    else TempData["RentalError"] = result.Error;

    return RedirectToAction(nameof(MesLocations));
}

    public async Task<IActionResult> MesLocations()
    {
        var user = await _userManager.GetUserAsync(User);

        // pas de Customer = jamais loué : liste vide, sans en créer un
        if (user?.CustomerId is not int customerId)
            return View(new List<RentalHistoryItemVm>());

        return View(await _rentalService.GetRentalHistoryAsync(customerId));
    }
    [HttpPost, ValidateAntiForgeryToken]
public async Task<IActionResult> Rendre(int id)
{
    var user = await _userManager.GetUserAsync(User);
    if (user?.CustomerId is not int customerId) return Forbid();

    var result = await _rentalService.ReturnAsync(customerId, id);

    if (result.Success) TempData["RentalSuccess"] = "Film rendu, merci !";
    else TempData["RentalError"] = result.Error;

    return RedirectToAction(nameof(MesLocations));
}
public async Task<IActionResult> Details(int id)
{
    var user = await _userManager.GetUserAsync(User);
    if (user?.CustomerId is not int customerId) return Forbid();

    var vm = await _rentalService.GetRentalDetailsAsync(customerId, id);
    return vm == null ? NotFound() : View(vm);
}
}
