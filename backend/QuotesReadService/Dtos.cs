using System;

namespace QuotesReadService.Contracts;

public record SyncReadQuoteDto(
    Guid QuoteId,
    Guid ClientId,
    Guid PropertyId,
    decimal Amount,
    int TermYears,
    string Currency,
    string Status,
    decimal? InterestRate,
    decimal? Tcea,
    decimal? MonthlyPayment,
    string? RiskSegment,
    DateTime CreatedAt
);
