using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Constants;
using TravelDataAccess.Models;
using TravelDataAccess.ViewModels;

namespace TravelDataAccess.Controllers;

public class AccountController : Controller
{
    private readonly TravelDbContext _context;
    private readonly ILogger<AccountController> _logger;

    public AccountController(TravelDbContext context, ILogger<AccountController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login()
    {
        if (HttpContext.Session.GetInt32(SessionKeys.CustomerId).HasValue)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var customer = await _context.Customers
            .Include(c => c.Role)
            .FirstOrDefaultAsync(c => c.Code == model.Code && c.Password == model.Password);

        if (customer == null)
        {
            model.ErrorMessage = "Thông tin đăng nhập không hợp lệ.";
            return View(model);
        }

        HttpContext.Session.SetInt32(SessionKeys.CustomerId, customer.CustomerId);
        HttpContext.Session.SetString(SessionKeys.CustomerName, customer.FullName);
        HttpContext.Session.SetString(SessionKeys.RoleName, customer.Role?.RoleName ?? "User");

        _logger.LogInformation("Customer {Code} signed in as {Role}", customer.Code, customer.Role?.RoleName);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }
}
