using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Constants;
using TravelDataAccess.Models;

namespace TravelDataAccess.Controllers;

public class TripsController : Controller
{
    private readonly TravelDbContext _context;

    public TripsController(TravelDbContext context)
    {
        _context = context;
    }

    private bool IsLoggedIn => HttpContext.Session.GetInt32(SessionKeys.CustomerId).HasValue;

    private bool IsAdmin => string.Equals(HttpContext.Session.GetString(SessionKeys.RoleName), "Admin", StringComparison.OrdinalIgnoreCase);

    private IActionResult RedirectToLogin() => RedirectToAction("Login", "Account");

    private IActionResult ForbidNonAdmin()
    {
        TempData["Error"] = "Bạn không có quyền truy cập chức năng này.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Index()
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        var trips = await _context.Trips
            .OrderBy(t => t.Destination)
            .ThenBy(t => t.Code)
            .ToListAsync();

        ViewBag.IsAdmin = IsAdmin;
        return View(trips);
    }

    public IActionResult Create()
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        return View(new Trip());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Trip trip)
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        if (!ModelState.IsValid)
        {
            return View(trip);
        }

        _context.Trips.Add(trip);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã tạo chuyến đi mới.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        var trip = await _context.Trips.FindAsync(id);
        if (trip == null)
        {
            return NotFound();
        }

        return View(trip);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Trip trip)
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        if (id != trip.TripId)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(trip);
        }

        try
        {
            _context.Update(trip);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật chuyến đi.";
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!TripExists(trip.TripId))
            {
                return NotFound();
            }

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        var trip = await _context.Trips.FirstOrDefaultAsync(t => t.TripId == id);
        if (trip == null)
        {
            return NotFound();
        }

        return View(trip);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!IsLoggedIn)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return ForbidNonAdmin();
        }

        var trip = await _context.Trips.FindAsync(id);
        if (trip == null)
        {
            return NotFound();
        }

        _context.Trips.Remove(trip);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Đã xóa chuyến đi.";
        return RedirectToAction(nameof(Index));
    }

    private bool TripExists(int id) => _context.Trips.Any(e => e.TripId == id);
}
