using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

public class ResetPasswordDto
{
    [Required(ErrorMessage = "New password is required")]
    public required string NewPassword { get; set; }
}