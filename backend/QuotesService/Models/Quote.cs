namespace QuotesService.Models;

public class Quote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Guid PropertyId { get; set; }

    // Amount = MONTO DEL PRÉSTAMO (autocalculado)
    public decimal Amount { get; set; }

    public int TermYears { get; set; }
    public string Currency { get; set; } = "PEN";
    public string RateType { get; set; } = "FIXED";

    public string Status { get; set; } = "REQUESTED";
    // REQUESTED, RISK_EVALUATED, PRICED, COMPLETED, REJECTED

    public int? RiskScore { get; set; }
    public string? RiskSegment { get; set; }
    public bool? Approved { get; set; }

    public decimal? InterestRate { get; set; }
    public decimal? Tcea { get; set; }
    public decimal? MonthlyPayment { get; set; }

    // NUEVO: para auditoría y UI/PDF
    public decimal PropertyValue { get; set; }
    public decimal DownPaymentPercent { get; set; }
    public decimal DownPaymentAmount { get; set; }

    // LTV (%) = (Amount/PropertyValue)*100
    public decimal Ltv { get; set; }

    public string SagaId { get; set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
