using Microsoft.AspNetCore.Identity;
using backend.Models;

namespace backend.Data;

public sealed class ApplicationUser : IdentityUser
{
    public required string IdentityNumber { get; set; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public bool HasVoted { get; set; }

    public Address? Address { get; set; }
    
}