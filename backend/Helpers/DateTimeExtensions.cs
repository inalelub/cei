namespace backend.Helpers;

public static class DateTimeExtensions
{
    /// <summary>Drops the minutes and smaller parts, keeping the <see cref="DateTime.Kind"/>.</summary>
    public static DateTime TruncateToHour(this DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, 0, 0, value.Kind);
}
