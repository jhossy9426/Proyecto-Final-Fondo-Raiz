using System;

namespace RiskEngineService.Contracts;

public record RiskInputDto(
    Guid ClientId,
    decimal Amount,
    int TermYears
);

public record RiskResultDto(
    int Score,
    string RiskSegment,
    bool Approved
);
