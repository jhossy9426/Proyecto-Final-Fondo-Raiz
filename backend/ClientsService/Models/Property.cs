namespace ClientsService.Models;

public class Property
{
    public Guid Id { get; set; }
    public Guid ClientId { get; set; }

    public string Alias { get; set; } = null!;

    // AHORA OPCIONAL
    public string? Type { get; set; }

    public string City { get; set; } = null!;
    public string Country { get; set; } = null!;
    public decimal Value { get; set; }

    public Client Client { get; set; } = null!;
}
