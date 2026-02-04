using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TravelDataAccess.Constants;
using TravelDataAccess.Models;

namespace TravelDataAccess.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var customerId = HttpContext.Session.GetInt32(SessionKeys.CustomerId);
        if (!customerId.HasValue)
        {
            return RedirectToAction("Login", "Account");
        }

        return RedirectToAction("Index", "Trips");
    }

    public IActionResult Privacy()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.CustomerId).HasValue)
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
