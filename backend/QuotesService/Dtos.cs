using System;

namespace QuotesService.Contracts;

public record QuoteRequestDto(
    Guid ClientId,
    Guid PropertyId,

    // NUEVO: valor de propiedad + % inicial (mínimo 20)
    decimal PropertyValue,
    decimal DownPaymentPercent,

    // YA EXISTÍA
    int TermYears,
    string Currency,
    string RateType,
    string? IdempotencyKey
);

public record QuoteResponseDto(
    Guid Id,
    Guid ClientId,
    Guid PropertyId,

    // Amount ahora es MONTO DEL PRÉSTAMO (autocalculado)
    decimal Amount,
    int TermYears,
    string Currency,
    string RateType,
    string Status,
    int? RiskScore,
    string? RiskSegment,
    bool? Approved,
    decimal? InterestRate,
    decimal? Tcea,
    decimal? MonthlyPayment,

    // NUEVOS CAMPOS (para UI/PDF/Docs)
    decimal PropertyValue,
    decimal DownPaymentPercent,
    decimal DownPaymentAmount,
    decimal Ltv,

    string SagaId,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record RiskResultDto(int Score, string RiskSegment, bool Approved);

public record PricingResultDto(decimal InterestRate, decimal Tcea, decimal MonthlyPayment);
