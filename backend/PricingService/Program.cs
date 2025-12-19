using PricingService.Contracts;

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
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "pricing-service" }));

// =====================================================
//  ENDPOINT PRINCIPAL DE PRICING
// =====================================================
//
// POST /internal/pricing/calculate
// Body: PricingInputDto (amount, termYears, riskSegment)
// Respuesta: PricingResultDto (interestRate, tcea, monthlyPayment)
//
app.MapPost("/internal/pricing/calculate", (PricingInputDto input) =>
{
    // 1) Definir una tasa base según segmento de riesgo
    decimal baseRate = input.RiskSegment.ToUpperInvariant() switch
    {
        "LOW"    => 8.0m,   // cliente bueno: menor tasa
        "MEDIUM" => 10.5m,
        "HIGH"   => 14.0m,  // cliente riesgoso: mayor tasa
        _        => 11.0m
    };

    // 2) Ajuste adicional por plazo
    if (input.TermYears > 25)
        baseRate += 0.8m;
    else if (input.TermYears > 20)
        baseRate += 0.4m;
    else if (input.TermYears <= 15)
        baseRate -= 0.3m;

    // 3) TCEA simple = tasa + 1 punto (simulación)
    decimal tcea = baseRate + 1.0m;

    // 4) Calcular cuota mensual con fórmula de anualidad
    //    payment = A * r / (1 - (1+r)^-n)
    //
    var monthlyRate = (double)baseRate / 100.0 / 12.0;
    var n = input.TermYears * 12;
    var amount = (double)input.Amount;

    double monthlyPaymentDouble;

    if (monthlyRate == 0)
    {
        monthlyPaymentDouble = amount / n;
    }
    else
    {
        monthlyPaymentDouble =
            amount * monthlyRate / (1 - Math.Pow(1 + monthlyRate, -n));
    }

    var result = new PricingResultDto(
        InterestRate: decimal.Round(baseRate, 2),
        Tcea: decimal.Round(tcea, 2),
        MonthlyPayment: decimal.Round((decimal)monthlyPaymentDouble, 2)
    );

    return Results.Ok(result);
});

app.Run();
