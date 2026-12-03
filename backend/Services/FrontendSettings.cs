namespace backend.Services;

/// <summary>Where the website lives, bound from the "Frontend" configuration section. Used to build the links in emails.</summary>
public sealed class FrontendSettings
{
    public const string SectionName = "Frontend";

    /// <summary>The address people open in their browser (not an internal container or service address), e.g. https://vote.example.org.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public static bool IsValidBaseUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https"
        && string.IsNullOrEmpty(uri.Query)
        && string.IsNullOrEmpty(uri.Fragment);
}

public static class FrontendSettingsExtensions
{
    /// <summary>
    /// Binds <see cref="FrontendSettings"/> and checks it when the app starts, so a missing or malformed
    /// address stops the API immediately instead of sending emails with broken links later.
    /// </summary>
    public static IServiceCollection AddFrontendSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FrontendSettings>()
            .Bind(configuration.GetSection(FrontendSettings.SectionName))
            .Validate(
                settings => FrontendSettings.IsValidBaseUrl(settings.BaseUrl),
                "Frontend:BaseUrl must be set to the public web address of the website, e.g. http://localhost:3000 (an absolute http or https URL with no query string).")
            .ValidateOnStart();

        return services;
    }
}
