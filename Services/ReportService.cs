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
        DateOnly start, end;
        if (range == "week")
        {
            (start, end) = StudioClock.WeekOf(day);
        }
        else if (range == "month")
        {
            start = new DateOnly(day.Year, day.Month, 1);
            end = start.AddMonths(1).AddDays(-1);
        }
        else
        {
            throw new ValidationException("range alanı week veya month olmalıdır.");
        }

        // Aidat satırları API'ye taşınmaz; SUM ve COUNT veritabanında çalışır.
        // Kayıt sayısı artsa bile en fazla 31 günlük toplam satırı gelir.
        var collected = repository.GetDailyCollections(start, end);
        // Bekleyen tutar: seçilen aralığın son ayına kadar ödenmemiş bütün aidatlar.
        var pending = repository.GetPendingTotal(end.ToString("yyyy-MM", CultureInfo.InvariantCulture));

        // Tahsilat olmayan günler de grafikte 0 olarak görünür.
        var days = new List<DailyCollectionDto>();
        for (var current = start; current <= end; current = current.AddDays(1))
        {
            var found = collected.FirstOrDefault(x => x.Date == current);
            days.Add(new DailyCollectionDto(current, found?.Total ?? 0, found?.Count ?? 0));
        }
        return new FinanceReportDto(range, start, end, collected.Sum(x => x.Total), collected.Sum(x => x.Count),
            pending.Total, pending.Count, days, "TRY");
    }
}
