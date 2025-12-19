namespace QuotesService.Models;

public class OutboxEvent
{
    public long Id { get; set; }
    public string Type { get; set; } = default!;   // quote.requested, quote.priced, etc.
    public string Payload { get; set; } = default!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
