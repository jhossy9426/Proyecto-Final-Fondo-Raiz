using System;

namespace ClientsService.Contracts;

public record ClientDto(
    string DocumentId,
    string FullName,
    DateTime? BirthDate,
    string EmploymentType,
    decimal MonthlyIncome,
    decimal MonthlyExpenses,
    string? Email,
    string? Phone
);

public record ClientResponse(
    Guid Id,
    string DocumentId,
    string FullName,
    DateTime? BirthDate,
    string EmploymentType,
    decimal MonthlyIncome,
    decimal MonthlyExpenses,
    string? Email,
    string? Phone
);

public record PropertyDto(
    string Alias,
    string Type,
    string City,
    string Country,
    decimal Value
);

public record PropertyResponse(
    Guid Id,
    Guid ClientId,
    string Alias,
    string Type,
    string City,
    string Country,
    decimal Value
);
