using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "Email is required")]
    public required string Email { get; set; }
}