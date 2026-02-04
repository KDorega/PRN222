using System.ComponentModel.DataAnnotations;
using TravelDataAccess.Models;

namespace TravelDataAccess.ViewModels;

public class BookingFormViewModel
{
    public int? BookingId { get; set; }

    [Required]
    [Display(Name = "Trip")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn chuyến đi hợp lệ.")]
    public int TripId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Booking Date")]
    public DateOnly BookingDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    public string Status { get; set; } = "Pending";

    public IEnumerable<Trip> Trips { get; set; } = Enumerable.Empty<Trip>();
}
