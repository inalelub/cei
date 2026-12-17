using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace backend.Services;

/// <summary>Request limits (votes per user, auth per browser IP), bound from the "RateLimiting" configuration section.</summary>
public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    public FixedWindowSettings Votes { get; set; } = new() { PermitLimit = 10, WindowSeconds = 60 };
    public FixedWindowSettings Auth { get; set; } = new() { PermitLimit = 10, WindowSeconds = 60 };
}

public sealed class FixedWindowSettings
{
    public int PermitLimit { get; set; }
    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimitPolicies
{
    public const string Votes = "votes";
    public const string Auth = "auth";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Each policy keeps its own counters, so login attempts do not use up the vote allowance.
            // Votes are counted per signed-in user: they all arrive from the frontend server, so an IP limit would be shared by every voter.
            options.AddPolicy(Votes, context => FixedWindow(context, UserOrClientIp(context), settings => settings.Votes));
            options.AddPolicy(Auth, context => FixedWindow(context, ClientIp(context), settings => settings.Auth));

            options.OnRejected = (rejection, _) =>
            {
                var httpContext = rejection.HttpContext;
                if (rejection.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                }

                httpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitPolicies)).LogWarning("Rate limit exceeded for {Method} {Path} from {ClientIp}",
                        SanitizeForLog(httpContext.Request.Method), SanitizeForLog(httpContext.Request.Path), SanitizeForLog(ClientIp(httpContext)));
                return ValueTask.CompletedTask;
            };
        });

        return services;
    }

    // UseForwardedHeaders has already replaced RemoteIpAddress with the browser's address when the request came from
    // the trusted frontend (see ForwardedHeadersSetup), so auth attempts are counted per browser, not shared by everyone.
    public static string ClientIp(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string SanitizeForLog(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Replace("\r", string.Empty).Replace("\n", string.Empty);

    // The prefixes keep a user id from ever sharing a counter with an address.
    private static string UserOrClientIp(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId ? $"user:{userId}" : $"ip:{ClientIp(context)}";

    private static RateLimitPartition<string> FixedWindow(HttpContext context, string partitionKey, Func<RateLimitSettings, FixedWindowSettings> select)
    {
        var settings = select(context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value);

        return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PermitLimit,
            Window = TimeSpan.FromSeconds(settings.WindowSeconds),
            QueueLimit = 0
        });
    }
}
