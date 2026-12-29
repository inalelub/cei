using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using backend.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Tests.integration;

public sealed class IdentityEndpointsTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string InitialPassword = "CorrectHorse1!";
    private const string NewPassword = "EvenBetter2!";
    private const string WrongPassword = "WrongPassword1!";
    private const int MaxFailedAttempts = 5;

    [Fact]
    public async Task Register_CreatesUserAndSendsConfirmationEmail()
    {
        var email = UniqueEmail();
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var messages = factory.EmailSender.Messages;
        var sentEmail = Assert.Single(messages);
        Assert.Equal(email, sentEmail.To);
        Assert.Equal("Confirm your email", sentEmail.Subject);

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.NotNull(await userManager.FindByEmailAsync(email));
    }

    [Theory]
    [InlineData("email", null, "Email")]
    [InlineData("email", "", "Email")]
    [InlineData("email", "not-an-email", "Email")]
    [InlineData("email", "two words@example.test", "Email")]
    [InlineData("email", "voter@localhost", "Email")]
    [InlineData("userName", "ab", "UserName")]
    [InlineData("firstName", null, "FirstName")]
    [InlineData("firstName", "   ", "FirstName")]
    [InlineData("firstName", "A", "FirstName")]
    [InlineData("firstName", "123", "FirstName")]
    [InlineData("firstName", "<b>", "FirstName")]
    [InlineData("firstName", "--", "FirstName")]
    [InlineData("firstName", "''", "FirstName")]
    [InlineData("lastName", null, "LastName")]
    [InlineData("lastName", "A", "LastName")]
    [InlineData("lastName", "123", "LastName")]
    [InlineData("lastName", "<b>", "LastName")]
    [InlineData("lastName", "--", "LastName")]
    [InlineData("lastName", "''", "LastName")]
    [InlineData("identityNumber", null, "IdentityNumber")]
    [InlineData("identityNumber", "900101", "IdentityNumber")]
    [InlineData("identityNumber", "9013015009087", "IdentityNumber")]
    [InlineData("identityNumber", "9001015009287", "IdentityNumber")]
    [InlineData("identityNumber", "0102295009087", "IdentityNumber")] // 2001 was not a leap year
    [InlineData("phoneNumber", null, "PhoneNumber")]
    [InlineData("phoneNumber", "", "PhoneNumber")]
    [InlineData("phoneNumber", "012345678", "PhoneNumber")]
    [InlineData("phoneNumber", "01234567890", "PhoneNumber")]
    [InlineData("phoneNumber", "01234abcde", "PhoneNumber")]
    [InlineData("phoneNumber", "0123456789\n", "PhoneNumber")]
    [InlineData("password", null, "Password")]
    [InlineData("password", "", "Password")]
    public async Task Register_ReturnsFieldErrorForInvalidInput(string field, string? value, string errorKey)
    {
        var request = RegistrationRequest(UniqueEmail());
        request[field] = value;

        await AssertRejected(request, errorKey);
    }

    [Theory]
    [InlineData("Zoë-Anaïs", "D'Oliveira")]
    [InlineData("André-Loïc", "O\u2019Brien")] // the curly apostrophe that phones insert
    [InlineData("Zoe\u0308", "Müller")] // ë as an e followed by a combining mark
    [InlineData("Łukasz", "van der Merwe")]
    [InlineData("Anna", "'t Hooft")]
    public async Task Register_AcceptsNamesWithApostrophesAndAccents(string firstName, string lastName)
    {
        var email = UniqueEmail();
        using var client = factory.CreateTestClient();
        var request = RegistrationRequest(email);
        request["firstName"] = firstName;
        request["lastName"] = lastName;

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.Equal(firstName, user?.FirstName);
        Assert.Equal(lastName, user?.LastName);
    }

    [Theory]
    [InlineData("email", "Email")]
    [InlineData("userName", "UserName")]
    [InlineData("firstName", "FirstName")]
    [InlineData("lastName", "LastName")]
    public async Task Register_ReturnsFieldErrorWhenLongerThanTheDatabaseColumn(string field, string errorKey)
    {
        var request = RegistrationRequest(UniqueEmail());
        request[field] = field == "email" ? new string('a', 117) + "@example.test" : new string('a', 129);

        await AssertRejected(request, errorKey);
    }

    [Theory]
    [InlineData("email", "Email")]
    [InlineData("firstName", "FirstName")]
    [InlineData("lastName", "LastName")]
    [InlineData("identityNumber", "IdentityNumber")]
    [InlineData("phoneNumber", "PhoneNumber")]
    [InlineData("password", "Password")]
    public async Task Register_ReturnsFieldErrorForAMissingField(string field, string errorKey)
    {
        var request = RegistrationRequest(UniqueEmail());
        request.Remove(field);

        await AssertRejected(request, errorKey);
    }

    [Fact]
    public async Task Register_ReturnsFieldErrorForApplicantsUnder18()
    {
        var request = RegistrationRequest(UniqueEmail());
        request["identityNumber"] = DateTime.UtcNow.AddYears(-17).ToString("yyMMdd") + "5009087";

        await AssertRejected(request, "IdentityNumber");
    }

    [Theory]
    [InlineData("Short1!", "PasswordTooShort")]
    [InlineData("lowercase1!", "PasswordRequiresUpper")]
    [InlineData("UPPERCASE1!", "PasswordRequiresLower")]
    [InlineData("NoNumbers!", "PasswordRequiresDigit")]
    [InlineData("NoSpecial1", "PasswordRequiresNonAlphanumeric")]
    public async Task Register_EnforcesTheSamePasswordRulesAsTheFrontend(string password, string errorCode)
    {
        var email = UniqueEmail();
        using var client = factory.CreateTestClient();
        var request = RegistrationRequest(email);
        request["password"] = password;

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await response.Content.ReadFromJsonAsync<IdentityError[]>();
        Assert.Equal(errorCode, Assert.Single(errors!).Code);
        await AssertNoUser(email);
    }

    [Theory]
    [InlineData("/api/auth/login", "userName", "UserName")]
    [InlineData("/api/auth/login", "password", "Password")]
    [InlineData("/api/auth/forgot-password", "email", "Email")]
    [InlineData("/api/auth/resend-confirmation", "email", "Email")]
    [InlineData("/api/auth/reset-password?email=voter@example.test&token=any", "newPassword", "NewPassword")]
    public async Task OtherAuthEndpoints_ReturnFieldErrorForNull(string url, string field, string errorKey)
    {
        using var client = factory.CreateTestClient();
        var request = new Dictionary<string, string?> { ["userName"] = "voter", ["password"] = InitialPassword, [field] = null };

        var response = await client.PostAsJsonAsync(url, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
        Assert.Equal(errorKey, Assert.Single(problem!.Errors).Key);
    }

    [Fact]
    public async Task Register_SavesTheAddressAndShowsItOnTheProfile()
    {
        var email = UniqueEmail();
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(email));
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var query = ReadEmailLinkQuery(Assert.Single(factory.EmailSender.Messages));
        await client.GetAsync(
            $"/api/auth/confirm-email?email={Uri.EscapeDataString(query["email"])}&token={Uri.EscapeDataString(query["token"])}");
        await Login(client, email);

        var profile = await client.GetFromJsonAsync<UserProfile>("/api/auth/me");

        Assert.Equal(new ProfileAddress("1 Church Street", "Arcadia", "Pretoria", "GP", "0083"), profile?.Address);
    }

    [Fact]
    public async Task Register_ReturnsBadRequestWithoutAnAddress()
    {
        var email = UniqueEmail();
        using var client = factory.CreateTestClient();
        var request = RegistrationRequest(email);
        request.Remove("address");

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AssertNoUser(email);
    }

    [Theory]
    [InlineData("street", null, "Address.Street")]
    [InlineData("street", "   ", "Address.Street")]
    [InlineData("suburb", "", "Address.Suburb")]
    [InlineData("city", null, "Address.City")]
    [InlineData("province", null, "Address.Province")]
    [InlineData("province", "99", "Address.Province")]
    [InlineData("postalCode", null, "Address.PostalCode")]
    [InlineData("postalCode", "123", "Address.PostalCode")]
    [InlineData("postalCode", "12345", "Address.PostalCode")]
    [InlineData("postalCode", "ABCD", "Address.PostalCode")]
    public async Task Register_ReturnsFieldErrorForInvalidAddress(string field, string? value, string errorKey)
    {
        var address = ValidAddress();
        address[field] = value;

        await AssertAddressRejected(address, errorKey);
    }

    [Fact]
    public async Task Register_ReturnsFieldErrorForTooLongStreet()
    {
        var address = ValidAddress();
        address["street"] = new string('a', 129);

        await AssertAddressRejected(address, "Address.Street");
    }

    [Fact]
    public async Task Register_ReturnsFieldErrorForNullAddress() => await AssertAddressRejected(null, "Address");

    [Fact]
    public async Task Register_AnswersAnExistingEmailLikeANewOne()
    {
        var existingEmail = UniqueEmail();
        await CreateUser(existingEmail);
        using var client = factory.CreateTestClient();

        var existing = await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(existingEmail));
        var fresh = await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(UniqueEmail()));

        await AssertSameAnswer(fresh, existing);
    }

    [Fact]
    public async Task Register_EmailsTheOwnerOfAnExistingAccountInsteadOfCreatingOne()
    {
        var email = UniqueEmail();
        var owner = await CreateUser(email);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(email));

        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        Assert.Equal(email, sentEmail.To);
        Assert.Equal("You already have an account", sentEmail.Subject);
        Assert.Contains("href=\"http://localhost:3000/login\"", sentEmail.HtmlMessage);
        Assert.Contains("href=\"http://localhost:3000/forgot-password\"", sentEmail.HtmlMessage);
        Assert.DoesNotContain("token=", sentEmail.HtmlMessage);

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal(owner.Id, (await userManager.FindByEmailAsync(email))?.Id);
    }

    [Fact]
    public async Task Register_ReportsAWeakPasswordWhetherOrNotTheEmailIsRegistered()
    {
        var existingEmail = UniqueEmail();
        await CreateUser(existingEmail);
        using var client = factory.CreateTestClient();
        var existingRequest = RegistrationRequest(existingEmail);
        existingRequest["password"] = "weak";
        var freshRequest = RegistrationRequest(UniqueEmail());
        freshRequest["password"] = "weak";

        var existing = await client.PostAsJsonAsync("/api/auth/register", existingRequest);
        var fresh = await client.PostAsJsonAsync("/api/auth/register", freshRequest);

        Assert.Equal(HttpStatusCode.BadRequest, fresh.StatusCode);
        await AssertSameAnswer(fresh, existing);
    }

    [Fact]
    public async Task Register_ReturnsBadRequestForDuplicateUserName()
    {
        var takenUserName = $"voter{Guid.NewGuid():N}";
        await CreateUser(UniqueEmail(), userName: takenUserName);
        using var client = factory.CreateTestClient();
        var request = RegistrationRequest(UniqueEmail());
        request["userName"] = takenUserName;

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("DuplicateUserName", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_RejectsAnotherEmailAddressAsTheUsernameWhetherOrNotItIsRegistered()
    {
        var registeredEmail = UniqueEmail();
        await CreateUser(registeredEmail);
        using var client = factory.CreateTestClient();
        var registeredRequest = RegistrationRequest(UniqueEmail());
        registeredRequest["userName"] = registeredEmail;
        var unknownRequest = RegistrationRequest(UniqueEmail());
        unknownRequest["userName"] = UniqueEmail();

        var registered = await client.PostAsJsonAsync("/api/auth/register", registeredRequest);
        var unknown = await client.PostAsJsonAsync("/api/auth/register", unknownRequest);

        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains("InvalidUserName", await unknown.Content.ReadAsStringAsync());
        await AssertSameAnswer(unknown, registered);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Register_UsesTheEmailAsTheUserNameWhenNoneIsGiven(string? userName)
    {
        var email = UniqueEmail();
        using var client = factory.CreateTestClient();
        var request = RegistrationRequest(email);
        request["userName"] = userName;

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal(email, (await userManager.FindByEmailAsync(email))?.UserName);
    }

    [Fact]
    public async Task Register_WithoutAUserNameAnswersAnExistingEmailLikeANewOne()
    {
        var existingEmail = UniqueEmail();
        await CreateUser(existingEmail);
        using var client = factory.CreateTestClient();
        var existingRequest = RegistrationRequest(existingEmail);
        existingRequest.Remove("userName");
        var freshRequest = RegistrationRequest(UniqueEmail());
        freshRequest.Remove("userName");

        var existing = await client.PostAsJsonAsync("/api/auth/register", existingRequest);
        var fresh = await client.PostAsJsonAsync("/api/auth/register", freshRequest);

        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        await AssertSameAnswer(fresh, existing);
    }

    [Fact]
    public async Task Login_AllowsConfirmedUserToRetrieveProfile()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userName = email,
            password = InitialPassword
        });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var profileResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorizedForInvalidPassword()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userName = email,
            password = "WrongPassword1!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsForbiddenForUnconfirmedUser()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userName = email,
            password = InitialPassword
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("EmailNotConfirmed", await ReadErrorCodes(response));
    }

    [Fact]
    public async Task Login_AnswersAWrongPasswordForAnUnconfirmedUserLikeAnUnknownUser()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        using var client = factory.CreateTestClient();

        var unconfirmed = await PostLogin(client, email, WrongPassword);
        var unknown = await PostLogin(client, UniqueEmail(), WrongPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, unconfirmed.StatusCode);
        await AssertSameAnswer(unknown, unconfirmed);
    }

    [Fact]
    public async Task Login_LocksTheAccountAfterRepeatedWrongPasswordsFromAnyAddress()
    {
        // Rate limits stay off; the derived host only adds the test header that sets each request's peer address.
        await using var app = factory.WithRateLimits(votes: int.MaxValue, auth: int.MaxValue);
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true, services: app.Services);
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        for (var attempt = 1; attempt <= MaxFailedAttempts; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { userName = email, password = WrongPassword }) };
            request.Headers.Add(PeerAddressFromTestHeader.HeaderName, $"203.0.113.{attempt}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
        }

        var locked = await PostLogin(client, email, InitialPassword);
        var wrongPassword = await PostLogin(client, UniqueEmail(), WrongPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        await AssertSameAnswer(wrongPassword, locked);
    }

    [Fact]
    public async Task Login_LocksAnUnconfirmedAccountAfterRepeatedWrongPasswords()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        using var client = factory.CreateTestClient();

        await FailLogins(client, email, MaxFailedAttempts);
        var response = await PostLogin(client, email, InitialPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnlocksTheAccountWhenTheLockEnds()
    {
        var email = UniqueEmail();
        var user = await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();
        await FailLogins(client, email, MaxFailedAttempts);

        // Identity reads the system clock, so move the end of the lock into the past instead of waiting for it.
        using (var scope = factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var stored = (await userManager.FindByIdAsync(user.Id))!;
            Assert.True(await userManager.IsLockedOutAsync(stored));
            await userManager.SetLockoutEndDateAsync(stored, DateTimeOffset.UtcNow.AddSeconds(-1));
        }

        var response = await PostLogin(client, email, InitialPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_UnlocksTheAccountAfterAPasswordReset()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();
        await FailLogins(client, email, MaxFailedAttempts);

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var query = ReadEmailLinkQuery(Assert.Single(factory.EmailSender.Messages, message => message.To == email));
        var resetResponse = await PostResetPassword(client, query["email"], query["token"]);
        var loginResponse = await PostLogin(client, email, NewPassword);

        Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task Login_ASuccessfulSignInClearsTheFailedAttempts()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();

        await FailLogins(client, email, MaxFailedAttempts - 1);
        Assert.Equal(HttpStatusCode.OK, (await PostLogin(client, email, InitialPassword)).StatusCode);
        await FailLogins(client, email, MaxFailedAttempts - 1);
        var response = await PostLogin(client, email, InitialPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ClearsAuthenticatedSession()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var logoutResponse = await client.PostAsync("/api/auth/logout", content: null);
        var profileResponse = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Found, profileResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmail_ConfirmsUserUsingRegistrationEmailToken()
    {
        var email = UniqueEmail();
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();
        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        var message = Assert.Single(factory.EmailSender.Messages);
        var query = ReadEmailLinkQuery(message);

        var response = await client.GetAsync(
            $"/api/auth/confirm-email?email={Uri.EscapeDataString(query["email"])}&token={Uri.EscapeDataString(query["token"])}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await userManager.FindByEmailAsync(email))?.EmailConfirmed);
    }

    [Fact]
    public async Task ConfirmEmail_AnswersAnUnknownEmailLikeABadToken()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        using var client = factory.CreateTestClient();

        var badToken = await client.GetAsync(
            $"/api/auth/confirm-email?email={Uri.EscapeDataString(email)}&token=invalid-token");
        var unknownEmail = await client.GetAsync(
            $"/api/auth/confirm-email?email={Uri.EscapeDataString(UniqueEmail())}&token=invalid-token");

        await AssertSameAnswer(badToken, unknownEmail);
    }

    [Fact]
    public async Task ConfirmEmail_ReturnsBadRequestForInvalidToken()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        using var client = factory.CreateTestClient();

        var response = await client.GetAsync(
            $"/api/auth/confirm-email?email={Uri.EscapeDataString(email)}&token=invalid-token");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ResendConfirmation_SendsEmailForExistingUser()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        Assert.Equal(email, sentEmail.To);
        Assert.Equal("Confirm your email", sentEmail.Subject);
    }

    [Fact]
    public async Task Register_ConfirmationLinkOpensTheFrontendConfirmPage()
    {
        var email = UniqueEmail();
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        await client.PostAsJsonAsync("/api/auth/register", RegistrationRequest(email));

        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        var link = new Uri(ReadEmailLink(sentEmail));
        Assert.Equal("http://localhost:3000/confirm-email", link.GetLeftPart(UriPartial.Path));
        Assert.Equal(email, ReadEmailLinkQuery(sentEmail)["email"]);
        Assert.DoesNotContain("localhost:5102", sentEmail.HtmlMessage);
        Assert.Contains("<a href=\"http://localhost:3000/confirm-email?", sentEmail.HtmlMessage);
    }

    [Fact]
    public async Task ResendConfirmation_ConfirmationLinkOpensTheFrontendConfirmPage()
    {
        var email = UniqueEmail();
        await CreateUser(email, emailConfirmed: false);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        await client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email });

        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        var link = new Uri(ReadEmailLink(sentEmail));
        Assert.Equal("http://localhost:3000/confirm-email", link.GetLeftPart(UriPartial.Path));
        Assert.Equal(email, ReadEmailLinkQuery(sentEmail)["email"]);
    }

    [Fact]
    public async Task ResendConfirmation_AnswersAnUnknownEmailLikeAKnownOneWithoutSendingAnything()
    {
        var knownEmail = UniqueEmail();
        var unknownEmail = UniqueEmail();
        await CreateUser(knownEmail, emailConfirmed: false);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        var known = await client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email = knownEmail });
        var unknown = await client.PostAsJsonAsync("/api/auth/resend-confirmation", new { email = unknownEmail });

        await AssertSameAnswer(known, unknown);
        Assert.DoesNotContain(factory.EmailSender.Messages, message => message.To == unknownEmail);
    }

    [Fact]
    public async Task ForgotPassword_SendsResetEmailForExistingUser()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        Assert.Equal(email, sentEmail.To);
        Assert.Equal("Reset your password", sentEmail.Subject);
    }

    [Fact]
    public async Task ForgotPassword_ResetLinkOpensTheFrontendResetPage()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });

        var sentEmail = Assert.Single(factory.EmailSender.Messages);
        var link = new Uri(ReadEmailLink(sentEmail));
        Assert.Equal("http://localhost:3000/reset-password", link.GetLeftPart(UriPartial.Path));
        Assert.Equal(email, ReadEmailLinkQuery(sentEmail)["email"]);
        Assert.DoesNotContain("localhost:5102", sentEmail.HtmlMessage);
        Assert.Contains("<a href=\"http://localhost:3000/reset-password?", sentEmail.HtmlMessage);
    }

    [Fact]
    public async Task ForgotPassword_AnswersAnUnknownEmailLikeAKnownOneWithoutSendingAnything()
    {
        var knownEmail = UniqueEmail();
        var unknownEmail = UniqueEmail();
        await CreateUser(knownEmail);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();

        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = knownEmail });
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = unknownEmail });

        await AssertSameAnswer(known, unknown);
        Assert.DoesNotContain(factory.EmailSender.Messages, message => message.To == unknownEmail);
    }

    [Fact]
    public async Task ResetPassword_ChangesPasswordUsingEmailToken()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();
        var forgotResponse = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);
        var message = Assert.Single(factory.EmailSender.Messages);
        var query = ReadEmailLinkQuery(message);
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/auth/reset-password?email={Uri.EscapeDataString(query["email"])}&token={Uri.EscapeDataString(query["token"])}")
        {
            Content = JsonContent.Create(new { newPassword = NewPassword })
        };

        var response = await client.SendAsync(request);
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userName = email,
            password = NewPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_AnswersAnUnknownEmailLikeABadToken()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();

        var badToken = await PostResetPassword(client, email, "invalid-token");
        var unknownEmail = await PostResetPassword(client, UniqueEmail(), "invalid-token");

        await AssertSameAnswer(badToken, unknownEmail);
        Assert.Contains("InvalidToken", await ReadErrorCodes(unknownEmail));
    }


    [Fact]
    public async Task ResetPassword_ReturnsBadRequestForInvalidToken()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/auth/reset-password?email={Uri.EscapeDataString(email)}&token=invalid-token")
        {
            Content = JsonContent.Create(new { newPassword = NewPassword })
        };

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("InvalidToken", await ReadErrorCodes(response));
    }

    [Fact]
    public async Task ResetPassword_ReturnsPasswordErrorCodesForWeakPassword()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        factory.EmailSender.Clear();
        using var client = factory.CreateTestClient();
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var query = ReadEmailLinkQuery(Assert.Single(factory.EmailSender.Messages));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/auth/reset-password?email={Uri.EscapeDataString(query["email"])}&token={Uri.EscapeDataString(query["token"])}")
        {
            Content = JsonContent.Create(new { newPassword = "weak" })
        };

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = await ReadErrorCodes(response);
        Assert.Contains(codes, code => code.StartsWith("Password"));
        Assert.DoesNotContain("InvalidToken", codes);
    }

    [Fact]
    public async Task Me_RedirectsToLoginWithoutAuthentication()
    {
        using var client = factory.CreateTestClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task Me_ReturnsAuthenticatedUserProfile()
    {
        var email = UniqueEmail();
        var user = await CreateUser(email, emailConfirmed: true);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await client.GetAsync("/api/auth/me");
        var profile = await response.Content.ReadFromJsonAsync<UserProfile>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(profile);
        Assert.Equal(email, profile.Email);
        Assert.Equal(user.FirstName, profile.FirstName);
        Assert.Equal(user.LastName, profile.LastName);
        Assert.Equal(user.IdentityNumber, profile.IdentityNumber);
        Assert.Equal(user.PhoneNumber, profile.PhoneNumber);
    }

    [Fact]
    public async Task UpdateMe_RefusesASignedOutCaller()
    {
        using var client = factory.CreateTestClient();

        var response = await client.PutAsJsonAsync("/api/auth/me", ProfileUpdateRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMe_SavesTheNewDetailsAndReturnsThem()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await client.PutAsJsonAsync("/api/auth/me", ProfileUpdateRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expectedAddress = new ProfileAddress("7 Long Street", "Gardens", "Cape Town", "WC", "8001");
        var returned = await response.Content.ReadFromJsonAsync<UserProfile>();
        var profile = await client.GetFromJsonAsync<UserProfile>("/api/auth/me");
        foreach (var shown in new[] { returned, profile })
        {
            Assert.Equal("Thandi", shown?.FirstName);
            Assert.Equal("Mokoena", shown?.LastName);
            Assert.Equal("0821234567", shown?.PhoneNumber);
            Assert.Equal(expectedAddress, shown?.Address);
        }
    }

    [Fact]
    public async Task UpdateMe_ChangesTheExistingAddressInsteadOfAddingAnother()
    {
        var email = UniqueEmail();
        var user = await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);
        await client.PutAsJsonAsync("/api/auth/me", ProfileUpdateRequest());
        var request = ProfileUpdateRequest();
        ((Dictionary<string, string?>)request["address"]!)["city"] = "Stellenbosch";

        var response = await client.PutAsJsonAsync("/api/auth/me", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var address = Assert.Single(db.Addresses.Where(a => a.ApplicationUserId == user.Id));
        Assert.Equal("Stellenbosch", address.City);
    }

    [Fact]
    public async Task UpdateMe_KeepsTheEmailAndIdNumber()
    {
        var email = UniqueEmail();
        var user = await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);
        var request = ProfileUpdateRequest();
        request["email"] = UniqueEmail();
        request["identityNumber"] = TestIdentityNumbers.Next();

        var response = await client.PutAsJsonAsync("/api/auth/me", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await client.GetFromJsonAsync<UserProfile>("/api/auth/me");
        Assert.Equal(email, profile?.Email);
        Assert.Equal(user.IdentityNumber, profile?.IdentityNumber);
    }

    [Theory]
    [InlineData("firstName", "A", "FirstName")]
    [InlineData("firstName", null, "FirstName")]
    [InlineData("lastName", "<b>", "LastName")]
    [InlineData("phoneNumber", "012345678", "PhoneNumber")]
    [InlineData("address", null, "Address")]
    public async Task UpdateMe_ReturnsFieldErrorForInvalidInput(string field, string? value, string errorKey)
    {
        var request = ProfileUpdateRequest();
        request[field] = value;

        await AssertProfileUpdateRejected(request, errorKey);
    }

    [Theory]
    [InlineData("street", "   ", "Address.Street")]
    [InlineData("province", "99", "Address.Province")]
    [InlineData("postalCode", "123", "Address.PostalCode")]
    public async Task UpdateMe_ReturnsFieldErrorForInvalidAddress(string field, string? value, string errorKey)
    {
        var request = ProfileUpdateRequest();
        ((Dictionary<string, string?>)request["address"]!)[field] = value;

        await AssertProfileUpdateRejected(request, errorKey);
    }

    [Fact]
    public async Task ChangePassword_RefusesASignedOutCaller()
    {
        using var client = factory.CreateTestClient();

        var response = await PostChangePassword(client, InitialPassword, NewPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ChangesThePasswordAndKeepsTheSessionSignedIn()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await PostChangePassword(client, InitialPassword, NewPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        using var other = factory.CreateTestClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLogin(other, email, InitialPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostLogin(other, email, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_RejectsAWrongCurrentPassword()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await PostChangePassword(client, WrongPassword, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["PasswordMismatch"], await ReadErrorCodes(response));
        using var other = factory.CreateTestClient();
        Assert.Equal(HttpStatusCode.OK, (await PostLogin(other, email, InitialPassword)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrentPasswordsLockTheAccountLikeSignIn()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        for (var attempt = 0; attempt < MaxFailedAttempts; attempt++)
        {
            await PostChangePassword(client, WrongPassword, NewPassword);
        }

        var response = await PostChangePassword(client, InitialPassword, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["PasswordMismatch"], await ReadErrorCodes(response));
        using var other = factory.CreateTestClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostLogin(other, email, InitialPassword)).StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ReturnsPasswordErrorCodesForAWeakPassword()
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await PostChangePassword(client, InitialPassword, "weak");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = await ReadErrorCodes(response);
        Assert.NotEmpty(codes);
        Assert.All(codes, code => Assert.StartsWith("Password", code));
        Assert.DoesNotContain("PasswordMismatch", codes);
    }

    [Theory]
    [InlineData("currentPassword", "CurrentPassword")]
    [InlineData("newPassword", "NewPassword")]
    public async Task ChangePassword_ReturnsFieldErrorForNull(string field, string errorKey)
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);
        var request = new Dictionary<string, string?> { ["currentPassword"] = InitialPassword, ["newPassword"] = NewPassword, [field] = null };

        var response = await client.PostAsJsonAsync("/api/auth/change-password", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
        Assert.Equal(errorKey, Assert.Single(problem!.Errors).Key);
    }

    private async Task<ApplicationUser> CreateUser(
        string email,
        bool emailConfirmed = true,
        string password = InitialPassword,
        string? userName = null,
        IServiceProvider? services = null)
    {
        using var scope = (services ?? factory.Services).CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = userName ?? email,
            Email = email,
            EmailConfirmed = emailConfirmed,
            FirstName = "Test",
            LastName = "Voter",
            IdentityNumber = TestIdentityNumbers.Next(),
            PhoneNumber = "0123456789"
        };

        var result = await userManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
        return user;
    }

    private static async Task Login(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userName = email,
            password = InitialPassword
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static Task<HttpResponseMessage> PostLogin(HttpClient client, string userName, string password) => client.PostAsJsonAsync("/api/auth/login", new { userName, password });

    private static async Task FailLogins(HttpClient client, string userName, int count)
    {
        for (var attempt = 0; attempt < count; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await PostLogin(client, userName, WrongPassword)).StatusCode);
        }
    }

    private async Task AssertAddressRejected(Dictionary<string, string?>? address, string errorKey)
    {
        var request = RegistrationRequest(UniqueEmail());
        request["address"] = address;

        await AssertRejected(request, errorKey);
    }

    // Registers and expects a validation error for that field only, and no account.
    private async Task AssertRejected(Dictionary<string, object?> request, string errorKey)
    {
        using var client = factory.CreateTestClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
        Assert.Equal(errorKey, Assert.Single(problem!.Errors).Key);
        if (request.GetValueOrDefault("email") is string email) await AssertNoUser(email);
    }

    // Signs in a new user, sends the update and expects a validation error for that field only.
    private async Task AssertProfileUpdateRejected(Dictionary<string, object?> request, string errorKey)
    {
        var email = UniqueEmail();
        await CreateUser(email);
        using var client = factory.CreateTestClient();
        await Login(client, email);

        var response = await client.PutAsJsonAsync("/api/auth/me", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblem>();
        Assert.Equal(errorKey, Assert.Single(problem!.Errors).Key);
    }

    private async Task AssertNoUser(string email)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByEmailAsync(email));
    }

    private static Dictionary<string, object?> RegistrationRequest(string email) => new()
    {
        ["email"] = email,
        ["userName"] = email,
        ["firstName"] = "Test",
        ["lastName"] = "Voter",
        ["identityNumber"] = TestIdentityNumbers.Next(),
        ["phoneNumber"] = "0123456789",
        ["password"] = InitialPassword,
        ["address"] = ValidAddress()
    };

    private static Dictionary<string, object?> ProfileUpdateRequest() => new()
    {
        ["firstName"] = "Thandi",
        ["lastName"] = "Mokoena",
        ["phoneNumber"] = "0821234567",
        ["address"] = new Dictionary<string, string?>
        {
            ["street"] = "7 Long Street",
            ["suburb"] = "Gardens",
            ["city"] = "Cape Town",
            ["province"] = "WC",
            ["postalCode"] = "8001"
        }
    };

    private static Dictionary<string, string?> ValidAddress() => new()
    {
        ["street"] = "1 Church Street",
        ["suburb"] = "Arcadia",
        ["city"] = "Pretoria",
        ["province"] = "GP",
        ["postalCode"] = "0083"
    };

    private static Dictionary<string, string> ReadEmailLinkQuery(SentEmail email)
    {
        var link = ReadEmailLink(email);
        return QueryHelpers.ParseQuery(new Uri(link).Query).ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
    }

    // The status and body must match, apart from the per-request trace id.
    private static async Task AssertSameAnswer(HttpResponseMessage expected, HttpResponseMessage actual)
    {
        Assert.Equal(expected.StatusCode, actual.StatusCode);
        Assert.Equal(await ReadBodyWithoutTraceId(expected), await ReadBodyWithoutTraceId(actual));
    }

    private static async Task<string> ReadBodyWithoutTraceId(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (text.Length == 0) return text; // A bare 401 has no body.

        var body = System.Text.Json.Nodes.JsonNode.Parse(text);
        if (body is System.Text.Json.Nodes.JsonObject problem) problem.Remove("traceId");
        return body?.ToJsonString() ?? string.Empty;
    }

    private static async Task<string[]> ReadErrorCodes(HttpResponseMessage response)
    {
        using var body = await System.Text.Json.JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return body.RootElement.GetProperty("codes").EnumerateArray().Select(code => code.GetString()!).ToArray();
    }

    // Prefers the clickable <a href="…"> (HTML-encoded in the email), and falls back to a plain address in the text.
    private static string ReadEmailLink(SentEmail email)
    {
        var anchor = Regex.Match(email.HtmlMessage, "href=\"([^\"]+)\"");
        if (anchor.Success) return WebUtility.HtmlDecode(anchor.Groups[1].Value);

        var plain = Regex.Match(email.HtmlMessage, @"https?://[^\s<>]+");
        Assert.True(plain.Success, "Expected the email body to include an absolute link.");
        return plain.Value;
    }
    
    private static Task<HttpResponseMessage> PostResetPassword(HttpClient client, string email, string token) => client.PostAsJsonAsync($"/api/auth/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}", new { newPassword = NewPassword });
    
    private static Task<HttpResponseMessage> PostChangePassword(HttpClient client, string currentPassword, string newPassword) => client.PostAsJsonAsync("/api/auth/change-password", new { currentPassword, newPassword });

    private static string UniqueEmail() => $"auth-{Guid.NewGuid():N}@example.test";

    private sealed record UserProfile(string? IdentityNumber, string? Email, string? FirstName, string? LastName, string? PhoneNumber, ProfileAddress? Address);

    private sealed record ProfileAddress(string Street, string Suburb, string City, string Province, string PostalCode);

    private sealed record ValidationProblem(Dictionary<string, string[]> Errors);
}
