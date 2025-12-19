namespace ClientsService.Models;

public class Client
{
    public Guid Id { get; set; }

    public string DocumentId { get; set; } = null!;

    // AHORA ES OPCIONAL
    public string? FullName { get; set; }

    public DateTime? BirthDate { get; set; }

    public string EmploymentType { get; set; } = null!;

    public decimal MonthlyIncome { get; set; }

    public decimal MonthlyExpenses { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public ICollection<Property> Properties { get; set; } = new List<Property>();
}
