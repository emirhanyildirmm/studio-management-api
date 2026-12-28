using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Npgsql;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Geçersiz giriş, bulunamayan kayıt ve veritabanı hatasını farklı HTTP durumlarıyla döndürür.
public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            // Servis kontrolünden sonra araya başka bir istek girerse veritabanı ilişkisi son güvencedir.
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation }
                => StatusCodes.Status409Conflict,
            NpgsqlException => StatusCodes.Status503ServiceUnavailable,
            _ => 0
        };
        // Tanınmayan hataları burada değiştirmeyiz; ASP.NET Core kendi hata akışını işletir.
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = status switch { 400 => "Giriş geçersiz.", 404 => "Kayıt bulunamadı.", 409 => "İşlem mevcut kayıtlarla çakışıyor.", _ => "Veritabanı işlemi tamamlanamadı." },
            Detail = context.Exception switch
            {
                // Veritabanının teknik mesajı kullanıcıya gösterilmez.
                PostgresException when status == 409 => "Kayıt başka kayıtlarla ilişkili veya zaten var. Listeyi yenileyip tekrar deneyin.",
                NpgsqlException => "Backend veritabanı bağlantısını ve şemasını kontrol edin.",
                _ => context.Exception.Message
            }
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
