using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

public class ChangePasswordDto
{
    [Required(ErrorMessage = "Current password is required")]
    public required string CurrentPassword { get; set; }

    [Required(ErrorMessage = "New password is required")]
    public required string NewPassword { get; set; }
}
