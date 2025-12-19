using System;

namespace PricingService.Contracts;

public record PricingInputDto(
    decimal Amount,
    int TermYears,
    string RiskSegment
);

public record PricingResultDto(
    decimal InterestRate,
    decimal Tcea,
    decimal MonthlyPayment
);
