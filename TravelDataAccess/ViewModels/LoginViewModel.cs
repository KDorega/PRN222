using System.ComponentModel.DataAnnotations;

namespace TravelDataAccess.ViewModels;

public class LoginViewModel
{
    [Required]
    [Display(Name = "Customer Code")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
}
