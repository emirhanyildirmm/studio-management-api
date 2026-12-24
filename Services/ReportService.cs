using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Haftalık ve aylık tahsilatı, bekleyen aidatlardan ayrı hesaplar.
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public FinanceReportDto GetFinanceReport(string? range, DateOnly? date)
    {
        var day = InputRules.ReportDate(date, clock.Today);
        var (start, end) = range switch
        {
            "week" => StudioClock.WeekOf(day),
            "month" => (new DateOnly(day.Year, day.Month, 1), new DateOnly(day.Year, day.Month, 1).AddMonths(1).AddDays(-1)),
            _ => throw new ValidationException("range alanı week veya month olmalıdır.")
        };

        // Aidat satırları API'ye taşınmaz; SUM ve COUNT veritabanında çalışır.
        // Kayıt sayısı artsa bile en fazla 31 günlük toplam satırı gelir.
        var collected = repository.GetDailyCollections(start, end);
        // Bekleyen tutar: seçilen aralığın son ayına kadar ödenmemiş bütün aidatlar.
        var pending = repository.GetPendingTotal(end.ToString("yyyy-MM", CultureInfo.InvariantCulture));

        // Tahsilat olmayan günler de grafikte 0 olarak görünür.
        var byDate = collected.ToDictionary(x => x.Date);
        var days = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1)
            .Select(start.AddDays)
            .Select(x => byDate.TryGetValue(x, out var found)
                ? new DailyCollectionDto(x, found.Total, found.Count)
                : new DailyCollectionDto(x, 0, 0))
            .ToArray();
        return new FinanceReportDto(range!, start, end, collected.Sum(x => x.Total), collected.Sum(x => x.Count),
            pending.Total, pending.Count, days, "TRY");
    }
}
