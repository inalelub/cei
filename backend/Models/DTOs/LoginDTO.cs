using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

public class LoginDto
{
    [Required(ErrorMessage = "Username is required")]
    public required string UserName { get; set; }

    [Required(ErrorMessage = "Password is required")]
    public required string Password { get; set; }
}