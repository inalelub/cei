using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

/// <summary>
/// The details a signed-in user can correct, with the same rules as <see cref="RegisterDto"/>. The ID number identifies the voter and the email
/// address signs them in, so neither can be changed here.
/// </summary>
public class UpdateProfileDto
{
    [Required(ErrorMessage = "First name is required")]
    [StringLength(128, MinimumLength = 2, ErrorMessage = "First name must be 2 to 128 characters long")]
    [RegularExpression(RegisterDto.NamePattern, ErrorMessage = "First name can only contain letters, spaces, hyphens and apostrophes")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Last name is required")]
    [StringLength(128, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 128 characters long")]
    [RegularExpression(RegisterDto.NamePattern, ErrorMessage = "Last name can only contain letters, spaces, hyphens and apostrophes")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression("^[0-9]{10}$", ErrorMessage = "Phone number must be 10 digits")]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Address is required")]
    public AddressDto Address { get; set; } = new();
}
