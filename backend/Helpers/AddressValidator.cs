using System.ComponentModel.DataAnnotations;
using backend.Models.DTOs;

namespace backend.Helpers;

/// <summary>
/// Checks a registration address against the data annotations on <see cref="AddressDto"/>.
/// Minimal APIs do not run them on their own.
/// </summary>
public static class AddressValidator
{
    /// <summary>
    /// Returns the errors keyed by request field (for example <c>Address.Street</c>), or an empty
    /// dictionary when the address is valid.
    /// </summary>
    public static Dictionary<string, string[]> Validate(AddressDto? address)
    {
        // `required` on the DTO still lets an explicit null through.
        if (address is null) return new() { [nameof(RegisterDto.Address)] = ["Address is required"] };

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(address, new ValidationContext(address), results, validateAllProperties: true);

        return results.GroupBy(result => $"{nameof(RegisterDto.Address)}.{result.MemberNames.First()}").ToDictionary(group => group.Key, group => group.Select(result => result.ErrorMessage!).ToArray());
    }
}
