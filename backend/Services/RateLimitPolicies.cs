using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace backend.Services;

/// <summary>Per-IP request limits, bound from the "RateLimiting" configuration section.</summary>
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

    public static IServiceCollection AddIpRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Each policy keeps its own counters, so login attempts do not use up the vote allowance.
            options.AddPolicy(Votes, context => PerClientIp(context, settings => settings.Votes));
            options.AddPolicy(Auth, context => PerClientIp(context, settings => settings.Auth));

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

    // RemoteIpAddress is the direct peer. Behind a reverse proxy it is the proxy's address, so enable forwarded headers (UseForwardedHeaders) there or every client will share a single limit.
    public static string ClientIp(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string SanitizeForLog(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Replace("\r", string.Empty).Replace("\n", string.Empty);

    private static RateLimitPartition<string> PerClientIp(HttpContext context, Func<RateLimitSettings, FixedWindowSettings> select)
    {
        var settings = select(context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value);

        return RateLimitPartition.GetFixedWindowLimiter(ClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PermitLimit,
            Window = TimeSpan.FromSeconds(settings.WindowSeconds),
            QueueLimit = 0
        });
    }
}
