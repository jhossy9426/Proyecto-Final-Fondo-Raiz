using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuotesService.Contracts;
using QuotesService.Data;
using QuotesService.Models;
using Microsoft.AspNetCore.Mvc;


var builder = WebApplication.CreateBuilder(args);

// ===================== DB =====================
builder.Services.AddDbContext<QuotesDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("QuotesDb")
        ?? "Data Source=quotes.db"
    )
);

// ===================== HTTP CLIENTS =====================
builder.Services.AddHttpClient("RiskEngine", client =>
{
    client.BaseAddress = new Uri("http://localhost:5003");
});

builder.Services.AddHttpClient("Pricing", client =>
{
    client.BaseAddress = new Uri("http://localhost:5004");
});

builder.Services.AddHttpClient("Notifications", client =>
{
    client.BaseAddress = new Uri("http://localhost:5005");
});

builder.Services.AddHttpClient("QuotesRead", client =>
{
    client.BaseAddress = new Uri("http://localhost:5006");
});

// (Opcional) ClientsService: ya NO es necesario para calcular LTV porque PropertyValue viene en el request.
// Si quieres dejarlo para “validar” que PropertyId exista, lo mantengo.
// Puedes comentar todo el bloque de consulta si no lo necesitas.
builder.Services.AddHttpClient("Clients", client =>
{
    client.BaseAddress = new Uri("http://localhost:5001");
});

// ===================== SWAGGER =====================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ===================== CREATE DB =====================
// EnsureCreated NO migra cambios. Si ya existe quotes.db, bórralo una vez.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ===================== HEALTH =====================
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "quotes-service" }));

// ===================== HELPERS =====================
static QuoteResponseDto ToQuoteResponse(Quote q) => new(
    q.Id,
    q.ClientId,
    q.PropertyId,
    q.Amount,
    q.TermYears,
    q.Currency,
    q.RateType,
    q.Status,
    q.RiskScore,
    q.RiskSegment,
    q.Approved,
    q.InterestRate,
    q.Tcea,
    q.MonthlyPayment,
    q.PropertyValue,
    q.DownPaymentPercent,
    q.DownPaymentAmount,
    q.Ltv,
    q.SagaId,
    q.CreatedAt,
    q.UpdatedAt
);

// ===================== ENDPOINTS =====================

// Crear cotización (Saga + Idempotencia + Outbox)
app.MapPost("/quotes", async (
    QuotesDbContext db,
    IHttpClientFactory httpClientFactory,
    [FromBody] QuoteRequestDto dto) =>
{
    // -------- VALIDACIONES (Regla de negocio) --------
    if (dto.PropertyValue <= 0)
        return Results.BadRequest(new { error = "propertyValue debe ser mayor a 0." });

    if (dto.DownPaymentPercent < 20 || dto.DownPaymentPercent >= 100)
        return Results.BadRequest(new { error = "La inicial mínima permitida es 20% (y menor a 100%)." });

    if (dto.TermYears <= 0)
        return Results.BadRequest(new { error = "termYears debe ser mayor a 0." });

    // -------- IDEMPOTENCY --------
    if (!string.IsNullOrWhiteSpace(dto.IdempotencyKey))
    {
        var existingKey = await db.IdempotencyKeys
            .FirstOrDefaultAsync(k => k.Key == dto.IdempotencyKey);

        if (existingKey is not null)
        {
            var existingQuote = await db.Quotes.FindAsync(existingKey.QuoteId);
            if (existingQuote is not null)
                return Results.Ok(ToQuoteResponse(existingQuote));
        }
    }

    // -------- (Opcional) Validar que PropertyId exista en ClientsService --------
    // Si tu frontend ya garantiza que PropertyId pertenece al cliente, puedes comentar esto.
    try
    {
        var clientsClient = httpClientFactory.CreateClient("Clients");
        var propsResponse = await clientsClient.GetAsync($"/clients/{dto.ClientId}/properties");
        propsResponse.EnsureSuccessStatusCode();

        using var propsStream = await propsResponse.Content.ReadAsStreamAsync();
        using var propsDoc = await JsonDocument.ParseAsync(propsStream);

        var exists = false;
        foreach (var p in propsDoc.RootElement.EnumerateArray())
        {
            if (p.TryGetProperty("id", out var idEl) &&
                Guid.TryParse(idEl.ToString().Trim('"'), out var pid) &&
                pid == dto.PropertyId)
            {
                exists = true;
                break;
            }
        }

        if (!exists)
            return Results.BadRequest(new { error = "propertyId no pertenece al cliente o no existe." });
    }
    catch
    {
        // Si ClientsService cae, NO queremos tumbar la cotización.
        // Si lo prefieres estricto, cambia por return Results.Problem(...)
    }

    // -------- CÁLCULOS OFICIALES --------
    var downPaymentAmount = Math.Round(dto.PropertyValue * (dto.DownPaymentPercent / 100m), 2);
    var loanAmount = Math.Round(dto.PropertyValue - downPaymentAmount, 2);

    if (loanAmount <= 0)
        return Results.BadRequest(new { error = "El monto del préstamo resultante debe ser mayor a 0." });

    var ltv = Math.Round((loanAmount / dto.PropertyValue) * 100m, 2);

    // -------- CREAR QUOTE --------
    var quote = new Quote
    {
        ClientId = dto.ClientId,
        PropertyId = dto.PropertyId,

        // Amount = préstamo autocalculado
        Amount = loanAmount,

        TermYears = dto.TermYears,
        Currency = dto.Currency,
        RateType = dto.RateType,

        Status = "REQUESTED",

        PropertyValue = dto.PropertyValue,
        DownPaymentPercent = dto.DownPaymentPercent,
        DownPaymentAmount = downPaymentAmount,
        Ltv = ltv
    };

    db.Quotes.Add(quote);

    if (!string.IsNullOrWhiteSpace(dto.IdempotencyKey))
    {
        db.IdempotencyKeys.Add(new IdempotencyKey
        {
            Key = dto.IdempotencyKey!,
            QuoteId = quote.Id
        });
    }

    // Outbox: QuoteRequested
    db.OutboxEvents.Add(new OutboxEvent
    {
        Type = "quote.requested",
        Payload = JsonSerializer.Serialize(new
        {
            quoteId = quote.Id,
            clientId = quote.ClientId,
            propertyId = quote.PropertyId,

            propertyValue = quote.PropertyValue,
            downPaymentPercent = quote.DownPaymentPercent,
            downPaymentAmount = quote.DownPaymentAmount,

            amount = quote.Amount, // préstamo
            termYears = quote.TermYears,
            currency = quote.Currency,
            ltv = quote.Ltv,
            sagaId = quote.SagaId
        })
    });

    await db.SaveChangesAsync();

    var riskClient = httpClientFactory.CreateClient("RiskEngine");
    var pricingClient = httpClientFactory.CreateClient("Pricing");
    var notificationsClient = httpClientFactory.CreateClient("Notifications");
    var quotesReadClient = httpClientFactory.CreateClient("QuotesRead");

    try
    {
        // -------- RISK --------
        var riskResponse = await riskClient.PostAsJsonAsync(
            "/internal/risk/evaluate",
            new { clientId = quote.ClientId, amount = quote.Amount, termYears = quote.TermYears }
        );

        riskResponse.EnsureSuccessStatusCode();
        var risk = await riskResponse.Content.ReadFromJsonAsync<RiskResultDto>();

        quote.RiskScore = risk!.Score;
        quote.RiskSegment = risk.RiskSegment;
        quote.Approved = risk.Approved;
        quote.Status = "RISK_EVALUATED";
        quote.UpdatedAt = DateTime.UtcNow;

        db.OutboxEvents.Add(new OutboxEvent
        {
            Type = "quote.risk.evaluated",
            Payload = JsonSerializer.Serialize(new
            {
                quoteId = quote.Id,
                score = quote.RiskScore,
                riskSegment = quote.RiskSegment,
                approved = quote.Approved,
                sagaId = quote.SagaId
            })
        });

        await db.SaveChangesAsync();

        if (!risk.Approved)
        {
            quote.Status = "REJECTED";
            quote.UpdatedAt = DateTime.UtcNow;

            db.OutboxEvents.Add(new OutboxEvent
            {
                Type = "quote.rejected",
                Payload = JsonSerializer.Serialize(new
                {
                    quoteId = quote.Id,
                    reason = "RiskEngineRejected",
                    sagaId = quote.SagaId
                })
            });

            await db.SaveChangesAsync();
            return Results.Ok(ToQuoteResponse(quote));
        }

        // -------- PRICING --------
        var pricingResponse = await pricingClient.PostAsJsonAsync(
            "/internal/pricing/calculate",
            new { amount = quote.Amount, termYears = quote.TermYears, riskSegment = quote.RiskSegment }
        );

        pricingResponse.EnsureSuccessStatusCode();
        var pricing = await pricingResponse.Content.ReadFromJsonAsync<PricingResultDto>();

        quote.InterestRate = pricing!.InterestRate;
        quote.Tcea = pricing.Tcea;
        quote.MonthlyPayment = pricing.MonthlyPayment;
        quote.Status = "COMPLETED";
        quote.UpdatedAt = DateTime.UtcNow;

        db.OutboxEvents.Add(new OutboxEvent
        {
            Type = "quote.priced",
            Payload = JsonSerializer.Serialize(new
            {
                quoteId = quote.Id,
                interestRate = quote.InterestRate,
                tcea = quote.Tcea,
                monthlyPayment = quote.MonthlyPayment,
                ltv = quote.Ltv,
                sagaId = quote.SagaId
            })
        });

        db.OutboxEvents.Add(new OutboxEvent
        {
            Type = "quote.completed",
            Payload = JsonSerializer.Serialize(new
            {
                quoteId = quote.Id,
                sagaId = quote.SagaId
            })
        });

        await db.SaveChangesAsync();

        // -------- READ MODEL (CQRS) --------
        _ = quotesReadClient.PostAsJsonAsync(
            "/internal/quotes-read/sync",
            new
            {
                quoteId = quote.Id,
                clientId = quote.ClientId,
                propertyId = quote.PropertyId,
                amount = quote.Amount,
                termYears = quote.TermYears,
                currency = quote.Currency,
                status = quote.Status,
                interestRate = quote.InterestRate,
                tcea = quote.Tcea,
                monthlyPayment = quote.MonthlyPayment,
                ltv = quote.Ltv,
                riskSegment = quote.RiskSegment,
                createdAt = quote.CreatedAt,

                // extras
                propertyValue = quote.PropertyValue,
                downPaymentPercent = quote.DownPaymentPercent,
                downPaymentAmount = quote.DownPaymentAmount
            });

        // -------- NOTIFICATION --------
        _ = notificationsClient.PostAsJsonAsync(
            "/internal/notifications/quote-completed",
            new
            {
                quoteId = quote.Id,
                clientId = quote.ClientId,
                amount = quote.Amount,
                ltv = quote.Ltv,
                downPaymentPercent = quote.DownPaymentPercent
            });

        return Results.Created($"/quotes/{quote.Id}", ToQuoteResponse(quote));
    }
    catch (Exception ex)
    {
        quote.Status = "REJECTED";
        quote.UpdatedAt = DateTime.UtcNow;

        db.OutboxEvents.Add(new OutboxEvent
        {
            Type = "quote.failed",
            Payload = JsonSerializer.Serialize(new
            {
                quoteId = quote.Id,
                error = ex.Message,
                sagaId = quote.SagaId
            })
        });

        await db.SaveChangesAsync();
        return Results.Problem("Error processing quote");
    }
});

// Historial por cliente (write model)
app.MapGet("/quotes", async (QuotesDbContext db, Guid clientId) =>
{
    var quotes = await db.Quotes
        .Where(q => q.ClientId == clientId)
        .OrderByDescending(q => q.CreatedAt)
        .ToListAsync();

    return Results.Ok(quotes.Select(ToQuoteResponse));
});

// Obtener cotización
app.MapGet("/quotes/{id:guid}", async (QuotesDbContext db, Guid id) =>
{
    var quote = await db.Quotes.FindAsync(id);
    return quote is null ? Results.NotFound() : Results.Ok(ToQuoteResponse(quote));
});

// Eventos de la cotización (debug)
app.MapGet("/quotes/{id:guid}/events", async (QuotesDbContext db, Guid id) =>
{
    var strId = id.ToString();
    var events = await db.OutboxEvents
        .Where(e => e.Payload.Contains(strId))
        .OrderBy(e => e.CreatedAt)
        .ToListAsync();

    return Results.Ok(events);
});

app.Run();
