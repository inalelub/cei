using System.ComponentModel.DataAnnotations;

namespace backend.Models.DTOs;

/// <summary>
/// A registration. The rules match <c>RegisterFormScheme</c> in frontend/lib/definitions.ts, and the lengths match the database columns.
/// The properties are not <c>required</c>, so that a missing field is reported by name instead of as unreadable JSON.
/// </summary>
public class RegisterDto
{
    // Letters and accents of any alphabet, with at least one letter. \u2019 is the curly apostrophe that phones insert.
    private const string NamePattern = @"^[\s'\u2019\-]*\p{L}[\p{L}\p{M}\s'\u2019\-]*$";

    // The pattern zod uses in the frontend. [EmailAddress] only looks for an @, so it lets through addresses that can't be emailed.
    private const string EmailPattern = @"^(?:[A-Za-z0-9_'+\-]+\.)*[A-Za-z0-9_'+\-]*[A-Za-z0-9_+-]@(?:[A-Za-z0-9][A-Za-z0-9\-]*\.)+[A-Za-z]{2,}$";

    // YYMMDD (valid month/day) + SSSS (gender) + C (citizenship: 0 or 1) + A + Z
    private const string IdentityNumberPattern = @"^\d{2}(?:(?:0[13578]|1[02])(?:0[1-9]|[12]\d|3[01])|(?:0[469]|11)(?:0[1-9]|[12]\d|30)|02(?:0[1-9]|[12]\d))\d{4}[01]\d{2}$";

    public const string IdentityNumberMessage = "ID number must be 13 digits and start with a valid birth date (YYMMDD)";

    [Required(ErrorMessage = "Email is required")]
    [StringLength(128, ErrorMessage = "Email must be 128 characters or fewer")]
    [RegularExpression(EmailPattern, ErrorMessage = "Email is not a valid email address")]
    public string Email { get; set; } = "";

    // Optional: a blank username becomes the email.
    [StringLength(128, ErrorMessage = "Username must be 128 characters or fewer")]
    [RegularExpression(@"^(\s*|.{3,})$", ErrorMessage = "Username must be at least 3 characters long")]
    public string? UserName { get; set; }

    [Required(ErrorMessage = "First name is required")]
    [StringLength(128, MinimumLength = 2, ErrorMessage = "First name must be 2 to 128 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "First name can only contain letters, spaces, hyphens and apostrophes")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Last name is required")]
    [StringLength(128, MinimumLength = 2, ErrorMessage = "Last name must be 2 to 128 characters long")]
    [RegularExpression(NamePattern, ErrorMessage = "Last name can only contain letters, spaces, hyphens and apostrophes")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "ID number is required")]
    [RegularExpression(IdentityNumberPattern, ErrorMessage = IdentityNumberMessage)]
    public string IdentityNumber { get; set; } = "";

    [Required(ErrorMessage = "Phone number is required")]
    [RegularExpression("^[0-9]{10}$", ErrorMessage = "Phone number must be 10 digits")]
    public string PhoneNumber { get; set; } = "";

    // The other password rules are Identity's (see IdentityOptions in Program.cs).
    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Address is required")]
    public AddressDto Address { get; set; } = new();
}
