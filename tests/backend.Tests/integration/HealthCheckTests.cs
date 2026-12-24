using System.Net;
using backend.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace backend.Tests.integration;

public sealed class HealthCheckTests
{
    private const int ApiPort = 8080;
    private const int HealthPort = 8081;

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task OutsideDevelopment_HealthEndpointsAnswerOnlyOnTheHealthPort(string path)
    {
        await using var factory = ProductionApi(options => options.UseInMemoryDatabase($"HealthTests-{Guid.NewGuid()}"));
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await Get(client, path, HealthPort)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Get(client, path, ApiPort)).StatusCode);
    }

    [Fact]
    public async Task Health_FailsWhileTheDatabaseIsUnreachable_ButAliveStillPasses()
    {
        // Nothing listens on port 1, so every connection attempt fails.
        await using var factory = ProductionApi(options => options.UseSqlServer(
            "Server=127.0.0.1,1;Database=cei;User Id=sa;Password=unused;Connect Timeout=2;TrustServerCertificate=True"));
        using var client = factory.CreateClient();

        var health = await Get(client, "/health", HealthPort);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
        // Only the overall status, not which check failed or why.
        Assert.Equal("Unhealthy", await health.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, (await Get(client, "/alive", HealthPort)).StatusCode);
    }

    private static Task<HttpResponseMessage> Get(HttpClient client, string path, int localPort)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(LocalPortFromTestHeader.HeaderName, localPort.ToString());
        return client.SendAsync(request);
    }

    // Production, so the health endpoints are restricted to HealthChecks:Port and no migrations run on startup.
    private static WebApplicationFactory<Program> ProductionApi(Action<DbContextOptionsBuilder> database) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HealthChecks:Port"] = HealthPort.ToString(),
                ["Frontend:BaseUrl"] = "http://localhost:3000",
                ["Election:Start"] = "2000-01-01T00:00:00Z",
                ["Election:End"] = "2100-01-01T00:00:00Z",
            }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<ApplicationDbContext>();
                services.AddDbContext<ApplicationDbContext>(database);
                services.AddTransient<IStartupFilter, LocalPortFromTestHeader>();
            });
        });
}

/// <summary>The test server has no real connection, so requests carrying <see cref="HeaderName"/> are treated as having arrived on that port.</summary>
public sealed class LocalPortFromTestHeader : IStartupFilter
{
    public const string HeaderName = "X-Test-Local-Port";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((context, nextMiddleware) =>
        {
            if (int.TryParse(context.Request.Headers[HeaderName], out var port)) context.Connection.LocalPort = port;
            return nextMiddleware(context);
        });
        next(app);
    };
}
