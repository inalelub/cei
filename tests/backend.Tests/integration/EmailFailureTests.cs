using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace backend.Tests.integration;

/// <summary>Uses the real email sender with a mail server that is down.</summary>
public sealed class EmailFailureTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public async Task Register_SucceedsWhenTheEmailCannotBeSent()
    {
        await using var app = WithMailServerDown();
        using var client = app.CreateClient();
        var email = UniqueEmail();

        var response = await Register(client, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = app.Services.CreateScope();
        Assert.NotNull(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync(email));
    }

    [Theory]
    [InlineData("/api/auth/forgot-password")]
    [InlineData("/api/auth/resend-confirmation")]
    public async Task MailServerDown_DoesNotRevealWhichEmailsAreRegistered(string endpoint)
    {
        await using var app = WithMailServerDown();
        using var client = app.CreateClient();
        var registeredEmail = UniqueEmail();
        await Register(client, registeredEmail);

        var registered = await client.PostAsJsonAsync(endpoint, new { email = registeredEmail });
        var unknown = await client.PostAsJsonAsync(endpoint, new { email = UniqueEmail() });

        Assert.Equal(HttpStatusCode.OK, registered.StatusCode);
        Assert.Equal(unknown.StatusCode, registered.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await registered.Content.ReadAsStringAsync());
    }

    private WebApplicationFactory<Program> WithMailServerDown() => factory.WithWebHostBuilder(builder =>
    {
        // Nothing listens on port 1, so connecting is refused.
        builder.UseSetting("Smtp:Host", "127.0.0.1");
        builder.UseSetting("Smtp:Port", "1");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddTransient<IEmailSender, EmailSender>();
        });
    });

    private static string UniqueEmail() => $"mail-down-{Guid.NewGuid():N}@example.test";

    private static Task<HttpResponseMessage> Register(HttpClient client, string email) => client.PostAsJsonAsync("/api/auth/register", new
    {
        email,
        firstName = "Test",
        lastName = "Voter",
        identityNumber = "900101" + Random.Shared.Next(0, 10_000).ToString("D4") + "087",
        phoneNumber = "0123456789",
        password = "CorrectHorse1!",
        address = new { street = "1 Church Street", suburb = "Arcadia", city = "Pretoria", province = "GP", postalCode = "0083" }
    });
}
