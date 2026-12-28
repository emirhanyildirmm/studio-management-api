namespace StudioManagement.Models;

// Veritabanının topladığı sonuçlardır; tek tek aidat satırı taşımazlar.
public record DailyCollection(DateOnly Date, decimal Total, int Count);
public record PendingTotal(decimal Total, int Count);
