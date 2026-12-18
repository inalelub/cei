using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace backend.Tests.integration;

public sealed class ErrorHandlingTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Fact]
    public async Task UnexpectedError_ReturnsProblemDetailsWithoutTheCause()
    {
        // Resolving the email sender fails, which stands in for any error the endpoints do not expect.
        await using var broken = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddTransient<IEmailSender>(_ => throw new InvalidOperationException("secret detail"))));
        using var client = broken.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@example.test" });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("secret detail", await response.Content.ReadAsStringAsync());
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(500, problem?.Status);
    }

    [Fact]
    public async Task MalformedJson_IsStillABadRequest()
    {
        using var client = factory.CreateTestClient();

        var response = await client.PostAsync("/api/auth/forgot-password", new StringContent("{ not json", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
