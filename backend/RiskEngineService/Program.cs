using RiskEngineService.Contracts;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Healthcheck
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "risk-engine" }));

// ==========================================
//   ENDPOINT PRINCIPAL DE RIESGO
// ==========================================
//
//   POST /internal/risk/evaluate
//   Body: RiskInputDto (clientId, amount, termYears)
//   Respuesta: RiskResultDto (score, segment, approved)
//
app.MapPost("/internal/risk/evaluate", (RiskInputDto input) =>
{
    // Modelo simple de score crediticio interno:
    // partimos de 700 y ajustamos según monto y plazo

    var score = 700;

    // Penalización por monto
    if (input.Amount > 400_000) score -= 80;
    else if (input.Amount > 250_000) score -= 40;
    else if (input.Amount < 150_000) score += 20;

    // Penalización / premio por plazo
    if (input.TermYears > 25) score -= 40;
    else if (input.TermYears > 20) score -= 20;
    else if (input.TermYears <= 15) score += 15;

    // Limitar rangos
    if (score > 850) score = 850;
    if (score < 450) score = 450;

    string segment;
    bool approved;

    if (score >= 750)
    {
        segment = "LOW";      // bajo riesgo
        approved = true;
    }
    else if (score >= 650)
    {
        segment = "MEDIUM";   // riesgo medio
        approved = true;
    }
    else
    {
        segment = "HIGH";     // alto riesgo
        approved = false;
    }

    var result = new RiskResultDto(
        Score: score,
        RiskSegment: segment,
        Approved: approved
    );

    return Results.Ok(result);
});

app.Run();
