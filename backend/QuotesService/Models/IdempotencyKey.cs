namespace QuotesService.Models;

public class IdempotencyKey
{
    public long Id { get; set; }
    public string Key { get; set; } = default!;
    public Guid QuoteId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
