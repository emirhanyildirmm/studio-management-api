namespace StudioManagement.DTOs;

// Tahsilat ve bekleyen aidat ayrı alanlardadır; birbirine eklenmez.
public record FinanceReportDto(
    string Range,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal CollectedTotal,
    int CollectedCount,
    decimal PendingTotal,
    int PendingCount,
    IReadOnlyList<DailyCollectionDto> Days,
    string Currency);

public record DailyCollectionDto(DateOnly Date, decimal Total, int Count);
