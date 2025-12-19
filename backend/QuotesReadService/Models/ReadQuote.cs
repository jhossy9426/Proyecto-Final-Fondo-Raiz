namespace QuotesReadService.Models;

public class ReadQuote
{
    public Guid QuoteId { get; set; }
    public Guid ClientId { get; set; }
    public Guid PropertyId { get; set; }

    public decimal Amount { get; set; }
    public int TermYears { get; set; }
    public string Currency { get; set; } = "PEN";
    public string Status { get; set; } = "REQUESTED";

    public decimal? InterestRate { get; set; }
    public decimal? Tcea { get; set; }
    public decimal? MonthlyPayment { get; set; }
    public string? RiskSegment { get; set; }

    public DateTime CreatedAt { get; set; }
}
