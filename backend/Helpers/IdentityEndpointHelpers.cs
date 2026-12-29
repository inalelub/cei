using System.Security.Claims;
using backend.Data;
using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace backend.Helpers;

/// <summary>
/// Validation and responses shared by the auth endpoints. The responses are built so that an anonymous caller
/// can't tell a registered email from an unknown one.
/// </summary>
public static class IdentityEndpointHelpers
{
    // Identity names its error codes after the IdentityErrorDescriber methods.
    public const string DuplicateEmailCode = nameof(IdentityErrorDescriber.DuplicateEmail);
    public const string DuplicateUserNameCode = nameof(IdentityErrorDescriber.DuplicateUserName);
    public const string InvalidUserNameCode = nameof(IdentityErrorDescriber.InvalidUserName);
    public const string InvalidTokenCode = nameof(IdentityErrorDescriber.InvalidToken);
    public const string PasswordMismatchCode = nameof(IdentityErrorDescriber.PasswordMismatch);
    public const string IdentityNumberTakenCode = "IdentityNumberTaken";
    public const string EmailNotConfirmedCode = "EmailNotConfirmed";

    /// <summary>
    /// Checks a password the way <see cref="SignInManager{TUser}.PasswordSignInAsync(string, string, bool, bool)"/> does with lockout on,
    /// for accounts it refuses before checking: a locked account fails, a wrong password counts towards the lock, and a right one clears the count.
    /// </summary>
    public static async Task<bool> CheckPasswordWithLockout(UserManager<ApplicationUser> userManager, ApplicationUser user, string password)
    {
        if (await userManager.IsLockedOutAsync(user)) return false;

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            return false;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return true;
    }

    /// <summary>The answer to an ID number that is well formed but can't be used, in the same shape as the rules on <see cref="RegisterDto"/>.</summary>
    public static IResult InvalidIdentityNumber(string message) => TypedResults.ValidationProblem( new Dictionary<string, string[]> { [nameof(RegisterDto.IdentityNumber)] = [message] });

    /// <summary>
    /// Runs Identity's user and password rules without saving, leaving out the rules that would reveal a registered email.
    /// </summary>
    public static async Task<List<IdentityError>> ValidateNewUser(UserManager<ApplicationUser> userManager, ApplicationUser user, string password)
    {
        var errors = new List<IdentityError>();

        // The username defaults to the email, and people may type their email as their username. Whether an email-shaped username is taken must never be reported, as it would reveal a registered email: when it is the email being registered, the existing account check deals with it, and any other email address is refused outright.
        var userNameIsAnEmail = user.UserName!.Contains('@');
        var userNameIsTheEmail = string.Equals(user.UserName, user.Email, StringComparison.OrdinalIgnoreCase);

        if (userNameIsAnEmail && !userNameIsTheEmail)
        {
            errors.Add(new IdentityError
            {
                Code = InvalidUserNameCode,
                Description = "Your username can't be an email address other than the one you're registering with."
            });
        }

        foreach (var validator in userManager.UserValidators)
        {
            var result = await validator.ValidateAsync(userManager, user);
            errors.AddRange(result.Errors.Where(error => error.Code != DuplicateEmailCode && !(userNameIsAnEmail && error.Code == DuplicateUserNameCode)));
        }

        foreach (var validator in userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(userManager, user, password);
            errors.AddRange(result.Errors);
        }

        return errors;
    }

    /// <summary>
    /// Handles a registration for an email that already has an account: nothing is created, the owner is told by email,
    /// and the caller gets the same answer as for a new email.
    /// </summary>
    public static async Task<IResult> AnswerExistingAccount(IEmailSender emailSender, string baseUrl, string email, ILogger logger)
    {
        await emailSender.SendEmailAsync(email, subject: "You already have an account", htmlMessage: EmailLinks.AccountExistsEmail(baseUrl));

        logger.LogWarning("Registration requested for an email address that already has an account.");
        return RegistrationAccepted();
    }
    
    /// <summary>
    /// The answer to every successful registration. It is the same for new and existing emails, so registration
    /// can't be used to find out which emails are registered.
    /// </summary>
    public static IResult RegistrationAccepted() => TypedResults.Ok(new { message = "Check your email to finish registering." });

    /// <summary>The answer to a failed email confirmation, for a bad or expired token and an unknown email alike.</summary>
    public static IResult EmailConfirmationFailed() => TypedResults.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Email confirmation failed",
        detail: "The confirmation link is invalid or has expired.");

    /// <summary>
    /// The answer to a valid confirmation link for an ID number that a confirmed account already has. Only the owner of the inbox
    /// gets this far, so it can say why: a real person whose ID number was taken needs to know.
    /// </summary>
    public static IResult IdentityNumberTaken() => TypedResults.Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Email confirmation failed",
        detail: "This ID number is already registered to another account.",
        extensions: new Dictionary<string, object?> { ["codes"] = new[] { IdentityNumberTakenCode } });

    /// <summary>Whether a save failed because a confirmed account already has the ID number (SQL Server error 2601: duplicate key in a unique index).</summary>
    public static bool IsIdentityNumberTaken(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 } sqlException && sqlException.Message.Contains(ApplicationDbContext.IdentityNumberIndex);

    /// <summary>Deletes an account with its address, which doesn't cascade. Votes stay, as they aren't linked to users.</summary>
    public static async Task DeleteAccount(ApplicationDbContext db, string userId)
    {
        // The account may still be tracked from a failed save, which would otherwise be retried.
        db.ChangeTracker.Clear();

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Addresses.Where(address => address.ApplicationUserId == userId).ExecuteDeleteAsync();
        await db.Users.Where(user => user.Id == userId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    /// <summary>The answer to a password reset with a bad or expired token, or an unknown email.</summary>
    public static IResult InvalidResetLink() => TypedResults.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        title: "Password reset failed",
        detail: "The reset link is invalid or has expired.",
        extensions: new Dictionary<string, object?> { ["codes"] = new[] { InvalidTokenCode } });
    
    /// <summary>Returns a 404 problem response when the authenticated user cannot be found in the database.</summary>
    public static IResult UserNotFound(ClaimsPrincipal userPrincipal, ILogger logger)
    {
        logger.LogWarning("Unable to retrieve authenticated user with subject {UserId}.", userPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));
    
        return TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "User not found",
            detail: "The authenticated user account could not be found.");
    }
    
    /// <summary>Retrieves the user's profile including their address and returns it as a JSON response.</summary>
    public static async Task<IResult> Profile(ApplicationDbContext db, ApplicationUser user)
    {
        var address = await db.Addresses.Where(a => a.ApplicationUserId == user.Id).Select(a => new { a.Street, a.Suburb, a.City, a.Province, PostalCode = a.ZipCode }).SingleOrDefaultAsync();
    
        return TypedResults.Ok(new { identityNumber = user.IdentityNumber, email = user.Email, firstName = user.FirstName, lastName = user.LastName, phoneNumber = user.PhoneNumber, address });
    }
}
