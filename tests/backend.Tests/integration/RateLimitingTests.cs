using System.Net;
using System.Net.Http.Json;
using backend.Data;
using backend.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Tests.integration;

public static class RateLimitTestExtensions
{
    // Test clients all share one (missing) remote IP, so the real limits would throttle the suite itself.
    public static IServiceCollection DisableRateLimits(this IServiceCollection services) =>
        services.PostConfigure<RateLimitSettings>(settings =>
        {
            settings.Votes.PermitLimit = int.MaxValue;
            settings.Auth.PermitLimit = int.MaxValue;
        });

    public static WebApplicationFactory<Program> WithRateLimits(this AuthApiFactory factory, int votes, int auth) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.PostConfigure<RateLimitSettings>(settings =>
            {
                settings.Votes.PermitLimit = votes;
                settings.Auth.PermitLimit = auth;
            });
            services.AddTransient<IStartupFilter, PeerAddressFromTestHeader>();
        }));
}

/// <summary>
/// The test server has no real connection, so requests carrying <see cref="HeaderName"/> are given that address
/// as their peer before any of the app's middleware runs (forwarded headers included), as if they arrived over TCP from it.
/// </summary>
public sealed class PeerAddressFromTestHeader : IStartupFilter
{
    public const string HeaderName = "X-Test-Peer-Address";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            if (IPAddress.TryParse(context.Request.Headers[HeaderName], out var peer)) context.Connection.RemoteIpAddress = peer;
            return nextMiddleware(context);
        });
        next(app);
    };
}

public sealed class RateLimitingTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string Password = "CorrectHorse1!";

    [Fact]
    public async Task Login_ReturnsTooManyRequestsOnceLimitIsReached()
    {
        await using var limited = factory.WithRateLimits(votes: 100, auth: 2);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var credentials = new { userName = "nobody@example.test", password = "wrong" };

        var first = await client.PostAsJsonAsync("/api/auth/login", credentials);
        var second = await client.PostAsJsonAsync("/api/auth/login", credentials);
        var third = await client.PostAsJsonAsync("/api/auth/login", credentials);

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.True(third.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task ForgotPassword_SharesTheAuthLimit()
    {
        await using var limited = factory.WithRateLimits(votes: 100, auth: 1);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        await client.PostAsJsonAsync("/api/auth/login", new { userName = "nobody@example.test", password = "wrong" });
        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@example.test" });

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Auth_LimitIsCountedPerBrowserBehindTheFrontend()
    {
        // Every auth request comes from the frontend server, so one browser using up the limit must not block another.
        await using var limited = factory.WithRateLimits(votes: 100, auth: 1);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var first = await LoginFrom(client, peer: Frontend, forwardedFor: "198.51.100.1");
        var firstAgain = await LoginFrom(client, peer: Frontend, forwardedFor: "198.51.100.1");
        var second = await LoginFrom(client, peer: Frontend, forwardedFor: "198.51.100.2");

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, firstAgain.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
    }

    [Fact]
    public async Task Auth_ForwardedForFromAnUntrustedCallerIsIgnored()
    {
        // A caller reaching the API directly cannot dodge the limit by claiming a new address on each request.
        await using var limited = factory.WithRateLimits(votes: 100, auth: 1);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var first = await LoginFrom(client, peer: "203.0.113.7", forwardedFor: "198.51.100.1");
        var second = await LoginFrom(client, peer: "203.0.113.7", forwardedFor: "198.51.100.2");

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task Auth_OnlyTheAddressTheFrontendAddedIsTrusted()
    {
        // A browser can put its own X-Forwarded-For in front of the frontend's entry; only the right-most one counts.
        await using var limited = factory.WithRateLimits(votes: 100, auth: 1);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var first = await LoginFrom(client, peer: Frontend, forwardedFor: "192.0.2.1, 198.51.100.1");
        var second = await LoginFrom(client, peer: Frontend, forwardedFor: "192.0.2.2, 198.51.100.1");

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task Vote_ReturnsTooManyRequestsOnceLimitIsReached()
    {
        // The auth limit is generous so signing in does not count against the vote limit being tested.
        await using var limited = factory.WithRateLimits(votes: 2, auth: 100);
        using var client = limited.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var email = $"ratelimit-{Guid.NewGuid():N}@example.test";
        await CreateConfirmedUser(limited, email);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        // A party that does not exist is rejected before any ballot is stored, which keeps this test off the
        // transaction path that the in-memory provider does not support.
        var first = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });
        var second = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });
        var third = await client.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });

        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task Vote_LimitIsCountedPerUserNotPerIp()
    {
        // Every vote reaches the API from the frontend server, so voters sharing an address must not share a limit.
        await using var limited = factory.WithRateLimits(votes: 1, auth: 100);
        using var firstVoter = await SignInNewVoter(limited);
        using var secondVoter = await SignInNewVoter(limited);

        var first = await firstVoter.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });
        var firstAgain = await firstVoter.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });
        var second = await secondVoter.PostAsJsonAsync("/api/voting/vote", new { partyId = 999999 });

        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, firstAgain.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    // The frontend server runs on the same machine in development, and loopback is trusted by default.
    private const string Frontend = "127.0.0.1";

    private static Task<HttpResponseMessage> LoginFrom(HttpClient client, string peer, string forwardedFor)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { userName = "nobody@example.test", password = "wrong" })
        };
        request.Headers.Add(PeerAddressFromTestHeader.HeaderName, peer);
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        return client.SendAsync(request);
    }

    private static async Task<HttpClient> SignInNewVoter(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var email = $"ratelimit-{Guid.NewGuid():N}@example.test";
        await CreateConfirmedUser(app, email);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    private static async Task CreateConfirmedUser(WebApplicationFactory<Program> app, string email)
    {
        using var scope = app.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var result = await userManager.CreateAsync(new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = "Test",
            LastName = "Voter",
            IdentityNumber = TestIdentityNumbers.Next(),
            PhoneNumber = "0123456789"
        }, Password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
    }
}
