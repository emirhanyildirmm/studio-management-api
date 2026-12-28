namespace StudioManagement.Services;

// Sunucunun konumu değişse bile “bugün” hesabı İstanbul saatine göre yapılır.
public class StudioClock
{
    private readonly TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));

    // Haftanın pazartesi ve pazar günlerini bulur. DayOfWeek pazarı 0 saydığı için (gün + 6) % 7 kullanılır.
    public static (DateOnly Start, DateOnly End) WeekOf(DateOnly date)
    {
        var start = date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
        return (start, start.AddDays(6));
    }
}
