using ClientsService.Contracts;
using ClientsService.Data;
using ClientsService.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configurar SQLite
builder.Services.AddDbContext<ClientsDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("ClientsDb")
        ?? "Data Source=clients.db"
    )
);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Migrar la base de datos al iniciar
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClientsDbContext>();
    db.Database.EnsureCreated();
}


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Healthcheck simple
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "clients-service" }));

// ===================== ENDPOINTS ==========================

// Crear / actualizar cliente
app.MapPost("/clients", async (ClientsDbContext db, ClientDto dto) =>
{
    var existing = await db.Clients
        .FirstOrDefaultAsync(c => c.DocumentId == dto.DocumentId);

    if (existing is null)
    {
        var client = new Client
        {
            DocumentId      = dto.DocumentId,
            FullName        = dto.FullName,
            BirthDate       = dto.BirthDate,
            EmploymentType  = dto.EmploymentType,
            MonthlyIncome   = dto.MonthlyIncome,
            MonthlyExpenses = dto.MonthlyExpenses,
            Email           = dto.Email,
            Phone           = dto.Phone
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync();

        return Results.Created($"/clients/{client.Id}", ToClientResponse(client));
    }
    else
    {
        existing.FullName        = dto.FullName;
        existing.BirthDate       = dto.BirthDate;
        existing.EmploymentType  = dto.EmploymentType;
        existing.MonthlyIncome   = dto.MonthlyIncome;
        existing.MonthlyExpenses = dto.MonthlyExpenses;
        existing.Email           = dto.Email;
        existing.Phone           = dto.Phone;

        await db.SaveChangesAsync();

        return Results.Ok(ToClientResponse(existing));
    }
});

// Obtener cliente por Id
app.MapGet("/clients/{id:guid}", async (ClientsDbContext db, Guid id) =>
{
    var client = await db.Clients
        .Include(c => c.Properties)
        .FirstOrDefaultAsync(c => c.Id == id);

    return client is null
        ? Results.NotFound()
        : Results.Ok(ToClientResponse(client));
});

// Registrar propiedad de un cliente
app.MapPost("/clients/{clientId:guid}/properties", async (
    ClientsDbContext db,
    Guid clientId,
    PropertyDto dto) =>
{
    var exists = await db.Clients.AnyAsync(c => c.Id == clientId);
    if (!exists)
        return Results.NotFound($"Client {clientId} not found");

    var property = new Property
    {
        ClientId = clientId,
        Alias    = dto.Alias,
        Type     = dto.Type,
        City     = dto.City,
        Country  = dto.Country,
        Value    = dto.Value
    };

    db.Properties.Add(property);
    await db.SaveChangesAsync();

    return Results.Created(
        $"/clients/{clientId}/properties/{property.Id}",
        ToPropertyResponse(property)
    );
});

// Actualizar cliente por Id
app.MapPut("/clients/{id:guid}", async (ClientsDbContext db, Guid id, ClientDto dto) =>
{
    var existing = await db.Clients.FirstOrDefaultAsync(c => c.Id == id);

    if (existing is null)
    {
        return Results.NotFound();
    }

    // Actualizamos campos
    existing.DocumentId      = dto.DocumentId;
    existing.FullName        = dto.FullName;
    existing.BirthDate       = dto.BirthDate;
    existing.EmploymentType  = dto.EmploymentType;
    existing.MonthlyIncome   = dto.MonthlyIncome;
    existing.MonthlyExpenses = dto.MonthlyExpenses;
    existing.Email           = dto.Email;
    existing.Phone           = dto.Phone;

    await db.SaveChangesAsync();

    return Results.Ok(ToClientResponse(existing));
});


// Listar propiedades de un cliente
app.MapGet("/clients/{clientId:guid}/properties", async (ClientsDbContext db, Guid clientId) =>
{
    var properties = await db.Properties
        .Where(p => p.ClientId == clientId)
        .ToListAsync();

    return Results.Ok(properties.Select(ToPropertyResponse));
});

app.Run();

// ===================== HELPERS ==========================

static ClientResponse ToClientResponse(Client c) => new(
    c.Id,
    c.DocumentId,
    c.FullName,
    c.BirthDate,
    c.EmploymentType,
    c.MonthlyIncome,
    c.MonthlyExpenses,
    c.Email,
    c.Phone
);

static PropertyResponse ToPropertyResponse(Property p) => new(
    p.Id,
    p.ClientId,
    p.Alias,
    p.Type,
    p.City,
    p.Country,
    p.Value
);
