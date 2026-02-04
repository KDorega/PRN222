using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TravelDataAccess.Constants;
using TravelDataAccess.Models;
using TravelDataAccess.ViewModels;

namespace TravelDataAccess.Controllers;

public class BookingsController : Controller
{
    private static readonly string[] AllowedStatuses = ["Pending", "Confirmed", "Cancelled"];

    private readonly TravelDbContext _context;

    public BookingsController(TravelDbContext context)
    {
        _context = context;
    }

    private int? CurrentCustomerId => HttpContext.Session.GetInt32(SessionKeys.CustomerId);

    private bool IsAdmin => string.Equals(HttpContext.Session.GetString(SessionKeys.RoleName), "Admin", StringComparison.OrdinalIgnoreCase);

    private IActionResult RedirectToLogin() => RedirectToAction("Login", "Account");

    public async Task<IActionResult> My(string filter = "all")
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        var query = _context.Bookings
            .Include(b => b.Trip)
            .Where(b => b.CustomerId == CurrentCustomerId)
            .AsQueryable();

        if (string.Equals(filter, "pending", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(b => b.Status == "Pending");
        }

        var bookings = await query
            .OrderBy(b => b.BookingDate)
            .ToListAsync();

        ViewBag.Filter = filter;
        ViewBag.IsAdmin = IsAdmin;
        return View(bookings);
    }

    public async Task<IActionResult> Create(int? tripId = null)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (tripId.HasValue)
        {
            var trip = await _context.Trips.FindAsync(tripId.Value);
            if (trip == null)
            {
                TempData["Error"] = "Chuyến đi không tồn tại.";
                return RedirectToAction("Index", "Trips");
            }

            var hasConfirmed = await HasConfirmedBookingAsync(tripId.Value);
            if (hasConfirmed || string.Equals(trip.Status, "Booked", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Phòng đã được xác nhận cho khách khác.";
                return RedirectToAction("Index", "Trips");
            }
        }

        ViewBag.IsAdmin = IsAdmin;
        var model = await BuildFormModel(tripId: tripId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!ModelState.IsValid)
        {
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = IsAdmin;
            return View(model);
        }

        var trip = await _context.Trips.FindAsync(model.TripId);
        if (trip == null)
        {
            ModelState.AddModelError(nameof(model.TripId), "Chuyến đi không tồn tại.");
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = IsAdmin;
            return View(model);
        }

        var hasConfirmed = await HasConfirmedBookingAsync(model.TripId);
        if (hasConfirmed || string.Equals(trip.Status, "Booked", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.TripId), "Phòng đã được xác nhận cho khách khác.");
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = IsAdmin;
            return View(model);
        }

        if (!IsAdmin && !string.Equals(trip.Status, "Available", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.TripId), "Phòng đã được khóa. Vui lòng chọn phòng khác.");
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = IsAdmin;
            return View(model);
        }

        var booking = new Booking
        {
            TripId = model.TripId,
            CustomerId = CurrentCustomerId.Value,
            BookingDate = model.BookingDate == default ? DateOnly.FromDateTime(DateTime.Today) : model.BookingDate,
            Status = IsAdmin ? model.Status : "Pending"
        };

        _context.Bookings.Add(booking);
        await _context.SaveChangesAsync();
        await SyncTripAvailabilityAsync(booking.TripId);
        TempData["Success"] = "Đã tạo booking mới.";

        return RedirectToAction(nameof(My));
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return Forbid();
        }

        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
        {
            return NotFound();
        }

        ViewBag.IsAdmin = true;
        var model = await BuildFormModel(booking);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookingFormViewModel model)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = true;
            return View(model);
        }

        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
        {
            return NotFound();
        }

        var originalTripId = booking.TripId;
        var targetTrip = await _context.Trips.FindAsync(model.TripId);
        if (targetTrip == null)
        {
            ModelState.AddModelError(nameof(model.TripId), "Chuyến đi không tồn tại.");
            model.Trips = await GetTripOptions(model.TripId);
            ViewBag.IsAdmin = true;
            return View(model);
        }

        if (string.Equals(model.Status, "Confirmed", StringComparison.OrdinalIgnoreCase))
        {
            var hasOtherConfirmed = await HasConfirmedBookingAsync(model.TripId, booking.BookingId);
            if (hasOtherConfirmed)
            {
                ModelState.AddModelError(nameof(model.TripId), "Phòng đã được xác nhận cho khách khác.");
                model.Trips = await GetTripOptions(model.TripId);
                ViewBag.IsAdmin = true;
                return View(model);
            }
        }

        booking.TripId = model.TripId;
        booking.BookingDate = model.BookingDate;
        booking.Status = model.Status;

        await _context.SaveChangesAsync();
        await SyncTripAvailabilityAsync(originalTripId);
        await SyncTripAvailabilityAsync(booking.TripId);
        TempData["Success"] = "Đã cập nhật booking.";

        return RedirectToAction(nameof(AdminList));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!AllowedStatuses.Contains(status))
        {
            TempData["Error"] = "Trạng thái không hợp lệ.";
            return IsAdmin ? RedirectToAction(nameof(AdminList)) : RedirectToAction(nameof(My));
        }

        var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.BookingId == id);
        if (booking == null)
        {
            return NotFound();
        }

        var ownsBooking = booking.CustomerId == CurrentCustomerId;
        if (!ownsBooking && !IsAdmin)
        {
            return Forbid();
        }

        if (!IsAdmin && status == "Confirmed")
        {
            TempData["Error"] = "Bạn không thể xác nhận booking của mình.";
            return RedirectToAction(nameof(My));
        }

        if (status == "Confirmed")
        {
            var hasOtherConfirmed = await HasConfirmedBookingAsync(booking.TripId, booking.BookingId);
            if (hasOtherConfirmed)
            {
                TempData["Error"] = "Phòng đã được xác nhận cho khách khác.";
                return IsAdmin ? RedirectToAction(nameof(AdminList)) : RedirectToAction(nameof(My));
            }
        }

        booking.Status = status;
        await _context.SaveChangesAsync();
        await SyncTripAvailabilityAsync(booking.TripId);
        TempData["Success"] = "Đã cập nhật trạng thái booking.";

        return IsAdmin ? RedirectToAction(nameof(AdminList)) : RedirectToAction(nameof(My));
    }

    public async Task<IActionResult> AdminList()
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return Forbid();
        }

        var bookings = await _context.Bookings
            .Include(b => b.Trip)
            .Include(b => b.Customer)
            .OrderBy(b => b.BookingDate)
            .ToListAsync();

        return View(bookings);
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return Forbid();
        }

        var booking = await _context.Bookings
            .Include(b => b.Trip)
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.BookingId == id);

        if (booking == null)
        {
            return NotFound();
        }

        return View(booking);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (CurrentCustomerId is null)
        {
            return RedirectToLogin();
        }

        if (!IsAdmin)
        {
            return Forbid();
        }

        var booking = await _context.Bookings.FindAsync(id);
        if (booking == null)
        {
            return NotFound();
        }

        var tripId = booking.TripId;

        _context.Bookings.Remove(booking);
        await _context.SaveChangesAsync();
        await SyncTripAvailabilityAsync(tripId);
        TempData["Success"] = "Đã xóa booking.";

        return RedirectToAction(nameof(AdminList));
    }

    private async Task<BookingFormViewModel> BuildFormModel(Booking? booking = null, int? tripId = null)
    {
        var selectedTripId = booking?.TripId ?? tripId ?? 0;
        var model = new BookingFormViewModel
        {
            BookingId = booking?.BookingId,
            TripId = selectedTripId,
            BookingDate = booking?.BookingDate ?? DateOnly.FromDateTime(DateTime.Today),
            Status = booking?.Status ?? (IsAdmin ? "Pending" : "Pending"),
            Trips = await GetTripOptions(selectedTripId)
        };

        if (!IsAdmin)
        {
            model.Status = "Pending";
        }

        return model;
    }

    private Task<List<Trip>> GetTripOptions(int? includeTripId = null)
    {
        var query = _context.Trips.AsQueryable();

        if (!IsAdmin)
        {
            if (includeTripId.HasValue)
            {
                query = query.Where(t => t.Status == "Available" || t.TripId == includeTripId.Value);
            }
            else
            {
                query = query.Where(t => t.Status == "Available");
            }
        }

        return query
            .OrderBy(t => t.Destination)
            .ThenBy(t => t.Code)
            .ToListAsync();
    }

    private Task<bool> HasConfirmedBookingAsync(int tripId, int? excludeBookingId = null)
    {
        var query = _context.Bookings
            .Where(b => b.TripId == tripId && b.Status == "Confirmed");

        if (excludeBookingId.HasValue)
        {
            query = query.Where(b => b.BookingId != excludeBookingId.Value);
        }

        return query.AnyAsync();
    }

    private async Task SyncTripAvailabilityAsync(int tripId)
    {
        if (tripId <= 0)
        {
            return;
        }

        var trip = await _context.Trips.FindAsync(tripId);
        if (trip == null)
        {
            return;
        }

        var hasConfirmed = await HasConfirmedBookingAsync(tripId);
        var desiredStatus = hasConfirmed ? "Booked" : "Available";

        if (!string.Equals(trip.Status, desiredStatus, StringComparison.OrdinalIgnoreCase))
        {
            trip.Status = desiredStatus;
            await _context.SaveChangesAsync();
        }
    }
}
