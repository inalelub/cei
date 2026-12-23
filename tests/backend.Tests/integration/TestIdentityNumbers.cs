namespace backend.Tests.integration;

/// <summary>
/// Hands out a different valid ID number on every call, since only one confirmed account may have each.
/// The birth dates start in 1990, so every holder is over 18.
/// </summary>
public static class TestIdentityNumbers
{
    private static int _issued;

    public static string Next()
    {
        var number = Interlocked.Increment(ref _issued);
        var birthDate = new DateOnly(1990, 1, 1).AddDays(number / 10_000);
        return $"{birthDate:yyMMdd}{number % 10_000:D4}087";
    }
}
