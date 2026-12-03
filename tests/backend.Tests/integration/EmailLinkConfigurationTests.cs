using backend.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace backend.Tests.integration;

public sealed class EmailLinkConfigurationTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    [Theory]
    [InlineData("http://localhost:3000", true)]
    [InlineData("https://vote.example.org", true)]
    [InlineData("https://vote.example.org/", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("localhost:3000", false)]
    [InlineData("/relative", false)]
    [InlineData("ftp://vote.example.org", false)]
    [InlineData("https://vote.example.org?x=1", false)]
    [InlineData("https://vote.example.org#top", false)]
    public void IsValidBaseUrl_AcceptsOnlyAbsoluteHttpAddresses(string? value, bool expected)
    {
        Assert.Equal(expected, FrontendSettings.IsValidBaseUrl(value));
    }

    [Fact]
    public void FrontendBaseUrl_ComesFromDevelopmentSettings()
    {
        var settings = factory.Services.GetRequiredService<IOptions<FrontendSettings>>().Value;

        Assert.Equal("http://localhost:3000", settings.BaseUrl);
    }

    [Fact]
    public void Startup_FailsWhenFrontendBaseUrlIsMissing()
    {
        using var missing = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Frontend:BaseUrl"] = "" })));

        var exception = Assert.ThrowsAny<Exception>(() => missing.CreateClient());

        Assert.Contains("Frontend:BaseUrl", exception.ToString());
    }

    [Fact]
    public void EmailedTokens_ExpireAfter15Minutes()
    {
        var options = factory.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;

        Assert.Equal(TimeSpan.FromMinutes(15), options.TokenLifespan);
    }
}
