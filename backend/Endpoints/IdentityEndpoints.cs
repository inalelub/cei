using System.Security.Claims;
using backend.Data;
using backend.Helpers;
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
        group.MapPost("/change-password", ChangePassword);
        group.MapPut("/me", UpdateUser);
        group.MapGet("/me", GetUser);
        return;

        static async Task<IResult> Register(UserManager<ApplicationUser> userManager, IEmailSender emailSender, IOptions<FrontendSettings> frontend, [FromBody] RegisterDto dto, ILogger<ApplicationUser> logger)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            
            // The rules on RegisterDto have already run. These two depend on today's date.
            if (!IdentityNumberParser.TryGetBirthDate(dto.IdentityNumber, today, out var birthDate))
            {
                logger.LogWarning("Registration rejected: invalid birth date in the ID number.");
                return InvalidIdentityNumber(RegisterDto.IdentityNumberMessage);
            }

            if (!IdentityNumberParser.IsAtLeast(birthDate, today, 18))
            {
                logger.LogWarning("Registration rejected: applicant is under {MinimumAge}.", 18);
                return InvalidIdentityNumber("You must be at least 18 years old to register");
            }

            var user = new ApplicationUser
            {
                UserName = string.IsNullOrWhiteSpace(dto.UserName) ? dto.Email : dto.UserName,
                Email = dto.Email,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                IdentityNumber = dto.IdentityNumber,
                PhoneNumber = dto.PhoneNumber,
                Address = dto.Address.ToAddress(),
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
            var result = await signInManager.PasswordSignInAsync(dto.UserName, dto.Password, isPersistent: false, lockoutOnFailure: true);

            // Identity refuses an unconfirmed account before it looks at the lock or the password, so both are checked here. Otherwise, any password would reveal that the account exists, and guesses at it would never lock it.
            if (result.IsNotAllowed)
            {
                // Only returned for an account that exists, and email confirmation is the only sign-in requirement.
                var user = (await userManager.FindByNameAsync(dto.UserName))!;

                if (await CheckPasswordWithLockout(userManager, user, dto.Password))
                {
                    logger.LogWarning("Sign-in denied for user {UserId}: email address is not confirmed.", user.Id);
                    return TypedResults.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Email confirmation required",
                        detail: "Confirm your email address before signing in.",
                        extensions: new Dictionary<string, object?> { ["codes"] = new[] { EmailNotConfirmedCode } });
                }

                logger.LogWarning("Sign-in failed for unconfirmed user {UserId}: wrong password or locked out.", user.Id);
                return TypedResults.Unauthorized();
            }

            // A locked account gets the same answer as a wrong password, so the lock doesn't reveal that the account exists.
            if (result.IsLockedOut)
            {
                logger.LogWarning("Sign-in refused: the account is locked after repeated failed attempts.");
                return TypedResults.Unauthorized();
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

static async Task<IResult> ConfirmEmail(UserManager<ApplicationUser> userManager, ApplicationDbContext db, [FromQuery] string email, [FromQuery] string token, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                logger.LogWarning("Email confirmation requested for an unknown email address.");
                return EmailConfirmationFailed();
            }

            IdentityResult result;

            // Registration doesn't check the ID number, so it can't reveal which ID numbers are taken; the unique index on confirmed accounts checks it here, after the token, so only the owner of the inbox finds out. Two confirmations at the same moment are caught the same way.
            try
            {
                result = await userManager.ConfirmEmailAsync(user, token);
            }
            catch (DbUpdateException exception) when (IsIdentityNumberTaken(exception))
            {
                await DeleteAccount(db, user.Id);
                logger.LogWarning("Email confirmation refused for user {UserId}: a confirmed account already has the ID number. The account was deleted.", user.Id);
                return IdentityNumberTaken();
            }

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

            // The owner has proved they hold the inbox, so they shouldn't have to wait out a lock someone else may have caused.
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);

            logger.LogInformation("Password for user {UserId} reset successfully.", user.Id);

            return TypedResults.Ok(new { message = "Password reset successfully." });
        }

        static async Task<IResult> ChangePassword(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ClaimsPrincipal userPrincipal, [FromBody] ChangePasswordDto dto, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.GetUserAsync(userPrincipal);
            if (user == null) return UserNotFound(userPrincipal, logger);

            if (!await CheckPasswordWithLockout(userManager, user, dto.CurrentPassword))
            {
                logger.LogWarning("Password change refused for user {UserId}: wrong current password or locked out.", user.Id);
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Password change failed",
                    detail: "Your current password is incorrect.",
                    extensions: new Dictionary<string, object?> { ["codes"] = new[] { PasswordMismatchCode } });
            }

            var result = await userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);

            if (!result.Succeeded)
            {
                logger.LogWarning("Failed to change the password of user {UserId}. Errors: {Errors}", user.Id, string.Join(", ", result.Errors.Select(error => error.Code)));
                return TypedResults.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Password change failed",
                    detail: string.Join(" ", result.Errors.Select(error => error.Description)),
                    // Lets the website show the broken password rules under the new password field.
                    extensions: new Dictionary<string, object?> { ["codes"] = result.Errors.Select(error => error.Code).ToArray() });
            }

            // The new password renews the security stamp, which signs out the user's other sessions when their cookies are next checked. A new cookie keeps this one signed in.
            await signInManager.RefreshSignInAsync(user);

            logger.LogInformation("Password for user {UserId} changed successfully.", user.Id);
            return TypedResults.Ok(new { message = "Password changed successfully." });
        }

        static async Task<IResult> GetUser(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ClaimsPrincipal userPrincipal, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.GetUserAsync(userPrincipal);
            if (user == null) return UserNotFound(userPrincipal, logger);

            logger.LogInformation("Retrieved profile for user {UserId} successfully.", user.Id);
            return await Profile(db, user);
        }

        // The user comes from the session, never from the request, so a user can only change their own details.
        static async Task<IResult> UpdateUser(UserManager<ApplicationUser> userManager, ApplicationDbContext db, ClaimsPrincipal userPrincipal, [FromBody] UpdateProfileDto dto, ILogger<ApplicationUser> logger)
        {
            var user = await userManager.GetUserAsync(userPrincipal);
            if (user == null) return UserNotFound(userPrincipal, logger);

            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.PhoneNumber = dto.PhoneNumber;

            // Loaded so the update below saves it with the user. Accounts created before an address was required get one now.
            await db.Entry(user).Reference(u => u.Address).LoadAsync();
            var address = dto.Address.ToAddress();

            if (user.Address is null)
            {
                user.Address = address;
            }
            else
            {
                user.Address.Street = address.Street;
                user.Address.Suburb = address.Suburb;
                user.Address.City = address.City;
                user.Address.Province = address.Province;
                user.Address.ZipCode = address.ZipCode;
            }

            var result = await userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                logger.LogError("Failed to update the profile of user {UserId}. Errors: {Errors}", user.Id, string.Join(", ", result.Errors.Select(error => error.Code)));
                return TypedResults.BadRequest(result.Errors);
            }

            logger.LogInformation("Updated profile for user {UserId} successfully.", user.Id);
            return await Profile(db, user);
        }
    }
}
