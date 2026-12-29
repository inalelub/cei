using System.ComponentModel.DataAnnotations;
using backend.Models.Enums;

namespace backend.Models.DTOs;

public class AddressDto
{
    [Required(ErrorMessage = "Street address is required")]
    [StringLength(128, ErrorMessage = "Street address must be 128 characters or fewer")]
    public string? Street { get; set; }

    [Required(ErrorMessage = "Suburb is required")]
    [StringLength(128, ErrorMessage = "Suburb must be 128 characters or fewer")]
    public string? Suburb { get; set; }

    [Required(ErrorMessage = "City is required")]
    [StringLength(128, ErrorMessage = "City must be 128 characters or fewer")]
    public string? City { get; set; }

    // Nullable so a missing province is rejected instead of defaulting to the first one.
    [Required(ErrorMessage = "Province is required")]
    [EnumDataType(typeof(Provinces), ErrorMessage = "Province is not valid")]
    public Provinces? Province { get; set; }

    [Required(ErrorMessage = "Postal code is required")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Postal code must be 4 digits")]
    public string? PostalCode { get; set; }

    /// <summary>The address to save. Only call it once the rules above have passed.</summary>
    public Address ToAddress() => new()
    {
        Street = Street!,
        Suburb = Suburb!,
        City = City!,
        Province = Province!.Value,
        ZipCode = PostalCode!,
    };
}
