namespace backend.Services;

/// <summary>When voting is open, bound from the "Election" configuration section. Both times are in UTC.</summary>
public sealed class ElectionSettings
{
    public const string SectionName = "Election";

    /// <summary>The first moment a vote is accepted.</summary>
    public DateTimeOffset Start { get; set; }

    /// <summary>The moment voting closes. A vote at exactly this time is rejected.</summary>
    public DateTimeOffset End { get; set; }

    public bool HasStarted(DateTimeOffset now) => now >= Start;

    public bool HasEnded(DateTimeOffset now) => now >= End;

    public bool IsValid() => Start != default && Start.Offset == TimeSpan.Zero && End.Offset == TimeSpan.Zero && Start < End;
}

public static class ElectionSettingsExtensions
{
    /// <summary>
    /// Binds <see cref="ElectionSettings"/> and checks it when the app starts, so a missing or malformed
    /// period stops the API immediately instead of leaving voting open or closed by accident.
    /// </summary>
    public static IServiceCollection AddElectionSettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ElectionSettings>()
            .Bind(configuration.GetSection(ElectionSettings.SectionName))
            .Validate(
                settings => settings.IsValid(),
                "Election:Start and Election:End must be set to UTC times, e.g. 2027-05-01T05:00:00Z, with Start before End.")
            .ValidateOnStart();

        return services;
    }
}
