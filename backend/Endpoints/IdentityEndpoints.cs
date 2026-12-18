using System.Security.Claims;
using System.Text.RegularExpressions;
using backend.Data;
using backend.Helpers;
using backend.Models;
using backend.Models.DTOs;
using backend.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static backend.Helpers.IdentityEndpointHelpers;

namespace backend.Endpoints;

public static class IdentityEndpoints
{
    public static void MapIdentityApiEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth").RequireAuthorization();

        // The anonymous POSTs are open to password guessing and email spam, so each is limited per client IP.
        group.MapPost("/register", Register).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/login", Login).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/logout", Logout);
        group.MapGet("/confirm-email", ConfirmEmail).AllowAnonymous();
        group.MapPost("/resend-confirmation", ResendConfirmation).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/forgot-password", ForgotPassword).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapPost("/reset-password", ResetPassword).AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        group.MapGet("/me", GetUser);
        return;

        static async Task<IResult> Register(UserManager<ApplicationUser> userManager, IEmailSender emailSender, IOptions<FrontendSettings> frontend, [FromBody] RegisterDto dto, ILogger<ApplicationUser> logger)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            
            if (!Regex.IsMatch(dto.IdentityNumber, ApplicationUser.IdentityNumberPattern) || !IdentityNumberParser.TryGetBirthDate(dto.IdentityNumber, today, out var birthDate))
            {
                logger.LogWarning("Registration rejected: invalid ID number format.");
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid ID number",
                    detail: "ID number must be 13 digits and start with a valid birth date (YYMMDD).");
            }

            if (!IdentityNumberParser.IsAtLeast(birthDate, today, 18))
            {
                logger.LogWarning("Registration rejected: applicant is under {MinimumAge}.", 18);
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Age requirement not met",
                    detail: $"You must be at least 18 years old to register.");
            }

            if (!Regex.IsMatch(dto.PhoneNumber ?? string.Empty, ApplicationUser.PhoneNumberPattern))
            {
                logger.LogWarning("Registration rejected: invalid phone number format.");
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid phone number",
                    detail: "Phone number must be 10 digits.");
            }

            var addressErrors = AddressValidator.Validate(dto.Address);
            
            if (addressErrors.Count > 0)
            {
                logger.LogWarning("Registration rejected: missing or invalid address.");
                return TypedResults.ValidationProblem(addressErrors);
            }

            var user = new ApplicationUser
            {
                UserName = string.IsNullOrWhiteSpace(dto.UserName) ? dto.Email : dto.UserName,
                Email = dto.Email,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                IdentityNumber = dto.IdentityNumber,
                PhoneNumber = dto.PhoneNumber,
                Address = new Address
                {
                    Street = dto.Address.Street!,
                    Suburb = dto.Address.Suburb!,
                    City = dto.Address.City!,
                    Province = dto.Address.Province!.Value,
                    ZipCode = dto.Address.PostalCode!,
                },
            };

            // Check the username and password before looking at the email, so a mistake there is reported whether the email is already registered.
            var validationErrors = await ValidateNewUser(userManager, user, dto.Password);
            
            if (validationErrors.Count > 0)
            {
                logger.LogWarning("Registration rejected: invalid username or password. Errors: {Errors}", string.Join(", ", validationErrors.Select(error => error.Code)));
                return TypedResults.BadRequest(validationErrors);
            }

            if (await userManager.FindByEmailAsync(user.Email) is not null)
            {
                return await AnswerExistingAccount(emailSender, frontend.Value.BaseUrl, user.Email, logger);
            }

            var result = await userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
            {
                // Someone registered the same email between the check above and now.
                if (result.Errors.Any(error => error.Code == DuplicateEmailCode))
                {
                    return await AnswerExistingAccount(emailSender, frontend.Value.BaseUrl, user.Email, logger);
                }

                logger.LogError("Failed to create user.");
                return TypedResults.BadRequest(result.Errors);
            }

            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var message = EmailLinks.ConfirmationEmail(frontend.Value.BaseUrl, user.Email, token);

            await emailSender.SendEmailAsync(user.Email, subject: "Confirm your email", htmlMessage: message);

            logger.LogInformation("User {UserId} created successfully.", user.Id);
            return RegistrationAccepted();
        }

        static async Task<IResult> Login(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, [FromBody] LoginDto dto, ILogger<ApplicationUser> logger)
        {
            var result = await signInManager.PasswordSignInAsync(dto.UserName, dto.Password, false, false);

            if (result.IsNotAllowed)
            {
                var user = await userManager.FindByNameAsync(dto.UserName);
                if (user is { EmailConfirmed: false })
                {
                    logger.LogWarning("Sign-in denied for user {UserId}: email address is not confirmed.", user.Id);
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Email confirmation required",
                        detail: "Confirm your email address before signing in.");
                }

                logger.LogWarning("Sign-in denied: account is not allowed to sign in.");
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Sign-in not allowed");
            }

            if (!result.Succeeded)
            {
                logger.LogWarning("Sign-in failed: invalid credentials.");
                return TypedResults.Unauthorized();
            }

            logger.LogInformation("User signed in successfully.");
            return TypedResults.Ok(new { message = "Login successful." });
        }

        static async Task<IResult> Logout(SignInManager<ApplicationUser> signInManager, ClaimsPrincipal userPrincipal, ILogger<ApplicationUser> logger)
        {
            await signInManager.SignOutAsync();
            logger.LogInformation("User {UserId} logged out successfully.", userPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));
            return TypedResults.Ok(new { message = "Logged out successfully." });
        }

        static async Task<IResult> ConfirmEmail(UserManager<ApplicationUser> userManager, [FromQuery] string email, [FromQuery] string token, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                logger.LogWarning("Email confirmation requested for an unknown email address.");
                return EmailConfirmationFailed();
            }

            var result = await userManager.ConfirmEmailAsync(user, token);
            
            if (!result.Succeeded)
            {
                logger.LogWarning("Email confirmation failed for user {UserId}. Errors: {Errors}", user.Id, string.Join(", ", result.Errors.Select(error => error.Code)));
                return EmailConfirmationFailed();
            }

            logger.LogInformation("Email confirmed successfully for user {UserId}.", user.Id);
            return TypedResults.Ok(new { message = "Email confirmed successfully." });
        }

        static async Task<IResult> ResendConfirmation(UserManager<ApplicationUser> userManager, IEmailSender emailSender, IOptions<FrontendSettings> frontend, [FromBody] ResendConfirmationDto dto, ILogger<ApplicationUser> logger)
        {
            var answer = TypedResults.Ok(new { message = "If an account uses this email, a new confirmation link is on its way." });

            var user = await userManager.FindByEmailAsync(dto.Email);
            
            if (user == null)
            {
                logger.LogWarning("Email confirmation requested for an unknown email address.");
                return answer;
            }

            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            var message = EmailLinks.ConfirmationEmail(frontend.Value.BaseUrl, user.Email!, token);

            await emailSender.SendEmailAsync(user.Email!, subject: "Confirm your email", htmlMessage: message);

            logger.LogInformation("New confirmation email requested for user {UserId}.", user.Id);
            return answer;
        }

        static async Task<IResult> ForgotPassword(UserManager<ApplicationUser> userManager, IEmailSender emailSender, IOptions<FrontendSettings> frontend, [FromBody] ForgotPasswordDto dto, ILogger<ApplicationUser> logger)
        {
            var answer = TypedResults.Ok(new { message = "If an account uses this email, a password reset link is on its way." });

            var user = await userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                logger.LogWarning("Password reset requested for an unknown email address.");
                return answer;
            }

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var message = EmailLinks.PasswordResetEmail(frontend.Value.BaseUrl, user.Email!, token);

            await emailSender.SendEmailAsync(user.Email!, subject: "Reset your password", htmlMessage: message);
            logger.LogInformation("Password reset email requested for user {UserId}.", user.Id);

            return answer;
        }

        static async Task<IResult> ResetPassword(UserManager<ApplicationUser> userManager, ILogger<ApplicationUser> logger, [FromBody] ResetPasswordDto dto, [FromQuery] string email, [FromQuery] string token)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                logger.LogWarning("Password reset requested for an unknown email address.");
                return InvalidResetLink();
            }

            var result = await userManager.ResetPasswordAsync(user, token, dto.NewPassword);
            
            if (!result.Succeeded)
            {
                logger.LogWarning("Failed to reset password for user {UserId}. Errors: {Errors}", user.Id, string.Join(", ", result.Errors.Select(error => error.Code)));

                if (result.Errors.Any(error => error.Code == InvalidTokenCode)) return InvalidResetLink();

                // Only reachable with a valid token, so the password rules can be reported as they are.
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Password reset failed",
                    detail: string.Join(" ", result.Errors.Select(error => error.Description)),
                    // Lets the website tell a bad link ("InvalidToken") from a password that breaks the rules ("Password…").
                    extensions: new Dictionary<string, object?> { ["codes"] = result.Errors.Select(error => error.Code).ToArray() });
            }

            logger.LogInformation("Password for user {UserId} reset successfully.", user.Id);

            return TypedResults.Ok(new { message = "Password reset successfully." });
        }

        static async Task<IResult> GetUser(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ClaimsPrincipal userPrincipal, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                logger.LogWarning(
                    "Unable to retrieve authenticated user with subject {UserId}.",
                    userPrincipal.FindFirstValue(ClaimTypes.NameIdentifier));

                return TypedResults.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "User not found",
                    detail: "The authenticated user account could not be found.");
            }

            var address = await db.Addresses.Where(a => a.ApplicationUserId == user.Id).Select(a => new { a.Street, a.Suburb, a.City, a.Province, PostalCode = a.ZipCode }).SingleOrDefaultAsync();

            logger.LogInformation("Retrieved profile for user {UserId} successfully.", user.Id);
            return TypedResults.Ok(new { identityNumber = user.IdentityNumber, email = user.Email, firstName = user.FirstName, lastName = user.LastName, address });
        }
    }
}
