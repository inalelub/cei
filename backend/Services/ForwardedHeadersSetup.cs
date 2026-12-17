using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace backend.Services;

/// <summary>
/// The frontend server, not the browser, calls the API, so every request's peer address is the frontend's.
/// The frontend passes the browser's address in X-Forwarded-For, and the API believes it only when the request
/// comes from an address listed here; anyone else's X-Forwarded-For is ignored, so a caller cannot pick their own IP.
/// </summary>
/// <remarks>
/// Bound from the "ForwardedHeaders" configuration section. Loopback is always trusted (the frontend runs on the same
/// machine in development); in a deployment, list the frontend's address(es), e.g. <c>ForwardedHeaders__KnownProxies__0</c>
/// or <c>ForwardedHeaders__KnownNetworks__0=10.0.0.0/24</c>.
/// </remarks>
public sealed class TrustedProxySettings
{
    public const string SectionName = "ForwardedHeaders";

    public string[] KnownProxies { get; set; } = [];
    public string[] KnownNetworks { get; set; } = [];
}

public static class ForwardedHeadersSetup
{
    public static IServiceCollection AddTrustedForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var trusted = configuration.GetSection(TrustedProxySettings.SectionName).Get<TrustedProxySettings>() ?? new TrustedProxySettings();

        // Parsed now so a mistyped address stops the API from starting, rather than failing the first request.
        var proxies = trusted.KnownProxies
            .Select(proxy => IPAddress.TryParse(proxy, out var address) ? address : throw Invalid(nameof(trusted.KnownProxies), proxy, "an IP address"))
            .ToArray();
        var networks = trusted.KnownNetworks
            .Select(network => System.Net.IPNetwork.TryParse(network, out var parsed) ? parsed : throw Invalid(nameof(trusted.KnownNetworks), network, "a network such as 10.0.0.0/24"))
            .ToArray();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;

            // Only the right-most X-Forwarded-For entry is used: the one the trusted frontend wrote. Anything to its left came from the browser.
            options.ForwardLimit = 1;

            // The defaults (loopback) stay; configured addresses are added to them.
            foreach (var proxy in proxies) options.KnownProxies.Add(proxy);
            foreach (var network in networks) options.KnownIPNetworks.Add(network);
        });

        return services;
    }

    private static InvalidOperationException Invalid(string setting, string value, string expected) =>
        new($"{TrustedProxySettings.SectionName}:{setting} contains '{value}', which is not {expected}.");
}
