using Microsoft.EntityFrameworkCore;
using QuotesReadService.Contracts;
using QuotesReadService.Data;
using QuotesReadService.Models;

var builder = WebApplication.CreateBuilder(args);

// DbContext con SQLite
builder.Services.AddDbContext<QuotesReadDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("QuotesReadDb")
        ?? "Data Source=quotesread.db"
    )
);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Migrar DB
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuotesReadDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Health
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "quotes-read-service" }));

// =====================================================
//  Endpoint interno para sincronizar read model
// =====================================================
app.MapPost("/internal/quotes-read/sync", async (
    QuotesReadDbContext db,
    SyncReadQuoteDto dto) =>
{
    var existing = await db.Quotes.FindAsync(dto.QuoteId);

    if (existing is null)
    {
        var rq = new ReadQuote
        {
            QuoteId       = dto.QuoteId,
            ClientId      = dto.ClientId,
            PropertyId    = dto.PropertyId,
            Amount        = dto.Amount,
            TermYears     = dto.TermYears,
            Currency      = dto.Currency,
            Status        = dto.Status,
            InterestRate  = dto.InterestRate,
            Tcea          = dto.Tcea,
            MonthlyPayment= dto.MonthlyPayment,
            RiskSegment   = dto.RiskSegment,
            CreatedAt     = dto.CreatedAt
        };

        db.Quotes.Add(rq);
    }
    else
    {
        existing.Status         = dto.Status;
        existing.InterestRate   = dto.InterestRate;
        existing.Tcea           = dto.Tcea;
        existing.MonthlyPayment = dto.MonthlyPayment;
        existing.RiskSegment    = dto.RiskSegment;
    }

    await db.SaveChangesAsync();
    return Results.Ok();
});

// =====================================================
//  API de lectura para el frontend / ApiGateway
// =====================================================

// Historial por cliente
app.MapGet("/quotes", async (QuotesReadDbContext db, Guid clientId) =>
{
    var quotes = await db.Quotes
        .Where(q => q.ClientId == clientId)
        .OrderByDescending(q => q.CreatedAt)
        .ToListAsync();

    return Results.Ok(quotes);
});

// Detalle por Id
app.MapGet("/quotes/{id:guid}", async (QuotesReadDbContext db, Guid id) =>
{
    var quote = await db.Quotes.FindAsync(id);
    return quote is null ? Results.NotFound() : Results.Ok(quote);
});

app.Run();
