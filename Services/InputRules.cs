using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace StudioManagement.Services;

// Farklı servislerin aynı ad ve para doğrulama kurallarını kullanmasını sağlar.
public static class InputRules
{
    // Ad alanının ortak kuralı: baştaki ve sondaki boşluk atılır, yalnızca boşluktan oluşan ad reddedilir.
    public static string Name(string? value, string field)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length < 2 || trimmed.Length > 100)
            throw new ValidationException($"{field} boş olamaz; 2-100 karakter olmalıdır.");
        return trimmed;
    }

    // “Salon 1” ile “salon 1” aynı ad sayılır; Türkçe İ/ı harfleri doğru karşılaştırılır.
    public static bool SameName(string first, string second) =>
        string.Compare(first, second, CultureInfo.GetCultureInfo("tr-TR"), CompareOptions.IgnoreCase) == 0;

    // Takvim ve rapor için makul yıl aralığı; uç tarihlerde hafta hesabı takvim sınırını aşmaz.
    public static DateOnly ReportDate(DateOnly? value, DateOnly fallback)
    {
        var date = value ?? fallback;
        if (date.Year is < 2000 or > 2100) throw new ValidationException("Tarih 2000-2100 yılları arasında olmalıdır.");
        return date;
    }

    public static decimal Money(decimal? value, string field)
    {
        // Geçersiz tutar yuvarlanıp kaydedilmez; iki basamağı aşarsa istek reddedilir.
        if (value is null || value < 0 || value > 1000000 || decimal.Round(value.Value, 2) != value)
            throw new ValidationException($"{field} 0-1000000 arasında, en fazla iki ondalık basamaklı olmalıdır.");
        return value.Value;
    }
}
