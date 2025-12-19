using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SMTP desde appsettings.json
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Health
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "notifications-service" }));

// ============================================================
// POST /internal/notifications/send-quote-pdf
// Body: { toEmail: "...", quote: {...} }
// ============================================================
app.MapPost("/internal/notifications/send-quote-pdf",
    (IOptions<SmtpOptions> smtpOpt, SendQuotePdfRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.ToEmail))
        return Results.BadRequest(new { error = "toEmail es requerido" });

    if (req.Quote is null)
        return Results.BadRequest(new { error = "quote es requerido" });

    var pdfBytes = QuotePdfGenerator.Generate(req.Quote);

    try
    {
        SendEmailWithPdfAttachment(smtpOpt.Value, req.ToEmail, req.Quote, pdfBytes);
        return Results.Ok(new { ok = true, message = "Correo enviado correctamente" });
    }
    catch (Exception ex)
    {
        return Results.Problem(title: "Error enviando correo", detail: ex.Message);
    }
})
.WithName("SendQuotePdf")
.WithOpenApi();


app.Run();

static void SendEmailWithPdfAttachment(SmtpOptions smtp, string toEmail, QuoteForPdf quote, byte[] pdfBytes)
{
    if (string.IsNullOrWhiteSpace(smtp.Host) || smtp.Port <= 0 ||
        string.IsNullOrWhiteSpace(smtp.User) || string.IsNullOrWhiteSpace(smtp.Pass))
    {
        throw new InvalidOperationException("Configuración SMTP incompleta en appsettings.json (Smtp:Host/Port/User/Pass).");
    }

    using var message = new MailMessage();
    message.From = new MailAddress(smtp.User, smtp.FromName ?? "Fondo Raíz", Encoding.UTF8);
    message.To.Add(toEmail);
    message.Subject = $"Cotización Hipotecaria - {quote.QuoteId}";
    message.Body = BuildEmailBody(quote);
    message.IsBodyHtml = true;

    using var ms = new MemoryStream(pdfBytes);
    var attachment = new Attachment(ms, $"cotizacion-{quote.QuoteId}.pdf", "application/pdf");
    message.Attachments.Add(attachment);

    using var client = new SmtpClient(smtp.Host, smtp.Port)
    {
        EnableSsl = true,
        Credentials = new NetworkCredential(smtp.User, smtp.Pass)
    };

    client.Send(message);
}

static string BuildEmailBody(QuoteForPdf q)
{
    string Money(decimal v) => $"S/ {v:N2}";
    return $@"
<div style='font-family: Arial, sans-serif; line-height: 1.4'>
  <h2>Fondo Raíz - Cotización Hipotecaria</h2>
  <p>Hola <b>{WebUtility.HtmlEncode(q.ClientFullName ?? "Cliente")}</b>,</p>
  <p>Adjuntamos el PDF con el detalle de tu cotización.</p>

  <h3>Resumen</h3>
  <ul>
    <li><b>ID Cotización:</b> {q.QuoteId}</li>
    <li><b>Estado:</b> {WebUtility.HtmlEncode(q.Status)}</li>
    <li><b>Monto:</b> {Money(q.Amount)}</li>
    <li><b>Plazo:</b> {q.TermYears} años</li>
    <li><b>Propiedad:</b> {WebUtility.HtmlEncode(q.PropertyAlias ?? "N/A")}</li>
    <li><b>Valor Propiedad:</b> {(q.PropertyValue.HasValue ? Money(q.PropertyValue.Value) : "N/A")}</li>
    <li><b>LTV:</b> {(q.Ltv.HasValue ? $"{q.Ltv.Value:0.00}%" : "N/A")}</li>
  </ul>

  <p style='color:#666'>Gracias por usar Fondo Raíz.</p>
</div>";
}

// ===================== DTOs / Options ======================

public record SendQuotePdfRequest(string ToEmail, QuoteForPdf Quote);

public record QuoteForPdf(
    Guid QuoteId,
    string Status,
    decimal Amount,
    int TermYears,
    string Currency,
    string RateType,
    decimal? InterestRate,
    decimal? Tcea,
    decimal? MonthlyPayment,
    decimal? RiskScore,
    string? RiskSegment,

    // Enriquecido
    string? ClientFullName,
    string? ClientDocumentId,
    decimal? ClientMonthlyIncome,

    string? PropertyAlias,
    string? PropertyCity,
    string? PropertyCountry,
    decimal? PropertyValue,

    // LTV (ya calculado y enviado)
    decimal? Ltv
);

public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Pass { get; set; } = "";
    public string? FromName { get; set; } = "Fondo Raíz";
}

// ===================== PDF Generator =======================

public static class QuotePdfGenerator
{
    private record AmortRow(
        int N,
        DateTime Date,
        decimal Payment,
        decimal Interest,
        decimal Principal,
        decimal Balance
    );

    private static List<AmortRow> BuildAmortizationSchedule(
        decimal principal,
        decimal annualRatePercent,
        int termYears,
        DateTime startDate,
        out decimal monthlyPayment
    )
    {
        var n = termYears * 12;
        if (n <= 0) throw new ArgumentException("termYears inválido");

        var r = annualRatePercent / 100m / 12m; // tasa mensual

        if (r == 0m)
            monthlyPayment = Math.Round(principal / n, 2);
        else
        {
            var onePlusR = 1m + r;
            var pow = (decimal)Math.Pow((double)onePlusR, n);
            monthlyPayment = Math.Round(principal * r * pow / (pow - 1m), 2);
        }

        var rows = new List<AmortRow>(n);
        var balance = principal;

        for (int i = 1; i <= n; i++)
        {
            var interest = Math.Round(balance * r, 2);
            var principalPart = Math.Round(monthlyPayment - interest, 2);

            if (i == n) // ajuste final por redondeo
            {
                principalPart = balance;
                monthlyPayment = Math.Round(interest + principalPart, 2);
            }

            balance = Math.Round(balance - principalPart, 2);
            if (balance < 0) balance = 0;

            rows.Add(new AmortRow(
                N: i,
                Date: startDate.AddMonths(i),
                Payment: monthlyPayment,
                Interest: interest,
                Principal: principalPart,
                Balance: balance
            ));
        }

        return rows;
    }

    public static byte[] Generate(QuoteForPdf q)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        string Money(decimal v) => $"S/ {v:N2}";

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(11));

                // ===== Header =====
                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("FONDO RAÍZ").FontSize(18).Bold();
                        col.Item().Text("Cotización de Crédito Hipotecario")
                            .FontSize(12).FontColor(Colors.Grey.Darken1);
                    });

                    row.ConstantItem(180).AlignRight().Column(col =>
                    {
                        col.Item().Text($"ID: {q.QuoteId}").Bold();
                        col.Item().Text($"Estado: {q.Status}");
                        col.Item().Text($"Fecha: {DateTime.Now:dd/MM/yyyy HH:mm}");
                    });
                });

                // ===== Content =====
                page.Content().PaddingTop(15).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Text("1) Información del Cliente").Bold().FontSize(13);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });

                        t.Cell().Text($"Nombre: {q.ClientFullName ?? "N/A"}");
                        t.Cell().Text($"Documento: {q.ClientDocumentId ?? "N/A"}");

                        t.Cell().Text($"Ingreso mensual: {(q.ClientMonthlyIncome.HasValue ? Money(q.ClientMonthlyIncome.Value) : "N/A")}");
                        t.Cell().Text($"Segmento riesgo: {q.RiskSegment ?? "N/A"}");
                    });

                    col.Item().Text("2) Información de la Propiedad").Bold().FontSize(13);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });

                        t.Cell().Text($"Alias: {q.PropertyAlias ?? "N/A"}");
                        t.Cell().Text($"Ubicación: {(q.PropertyCity ?? "N/A")}, {(q.PropertyCountry ?? "N/A")}");

                        t.Cell().Text($"Valor: {(q.PropertyValue.HasValue ? Money(q.PropertyValue.Value) : "N/A")}");
                        t.Cell().Text($"LTV: {(q.Ltv.HasValue ? $"{q.Ltv.Value:0.00}%" : "N/A")}");
                    });

                    col.Item().Text("3) Detalles del Préstamo").Bold().FontSize(13);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });

                        t.Cell().Text($"Monto solicitado: {Money(q.Amount)}");
                        t.Cell().Text($"Plazo: {q.TermYears} años");

                        t.Cell().Text($"Moneda: {q.Currency}");
                        t.Cell().Text($"Tipo de tasa: {q.RateType}");
                    });

                    col.Item().Text("4) Resultados").Bold().FontSize(13);
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn();
                            c.RelativeColumn();
                            c.RelativeColumn();
                        });

                        t.Cell().Text($"Tasa: {(q.InterestRate.HasValue ? $"{q.InterestRate.Value:0.00}%" : "N/A")}");
                        t.Cell().Text($"TCEA: {(q.Tcea.HasValue ? $"{q.Tcea.Value:0.00}%" : "N/A")}");
                        t.Cell().Text($"Cuota: {(q.MonthlyPayment.HasValue ? Money(q.MonthlyPayment.Value) : "N/A")}");

                        t.Cell().ColumnSpan(3).PaddingTop(6)
                            .Text($"Puntaje riesgo: {(q.RiskScore.HasValue ? q.RiskScore.Value.ToString("0.00") : "N/A")}");
                    });

                    // ====== 5) Cronograma (Opción B) SOLO si COMPLETED ======
                    if (q.Status == "COMPLETED" &&
                        q.InterestRate.HasValue &&
                        q.TermYears > 0 &&
                        q.Amount > 0)
                    {
                        col.Item().PaddingTop(8).Text("5) Cronograma de Pagos (Resumen)").Bold().FontSize(13);

                        var start = DateTime.Now.Date;
                        var schedule = BuildAmortizationSchedule(
                            principal: q.Amount,
                            annualRatePercent: q.InterestRate.Value,
                            termYears: q.TermYears,
                            startDate: start,
                            out var computedMonthly
                        );

                        var head = schedule.Take(12).ToList();
                        var tail = schedule.Count > 24 ? schedule.TakeLast(12).ToList()
                                                       : schedule.Skip(12).ToList();

                        col.Item().PaddingBottom(6)
                            .Text($"Cuota referencial: {Money(computedMonthly)} | Total cuotas: {schedule.Count} meses")
                            .FontSize(10).FontColor(Colors.Grey.Darken1);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(30);   // #
                                c.ConstantColumn(70);   // Fecha
                                c.RelativeColumn();     // Cuota
                                c.RelativeColumn();     // Interés
                                c.RelativeColumn();     // Capital
                                c.RelativeColumn();     // Saldo
                            });

                            table.Header(h =>
                            {
                                h.Cell().Element(HeaderCell).Text("#");
                                h.Cell().Element(HeaderCell).Text("Fecha");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Cuota");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Interés");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Capital");
                                h.Cell().Element(HeaderCell).AlignRight().Text("Saldo");

                                static IContainer HeaderCell(IContainer c) =>
                                    c.PaddingVertical(4)
                                     .PaddingHorizontal(3)
                                     .Background(Colors.Grey.Lighten3)
                                     .DefaultTextStyle(x => x.FontSize(9).SemiBold());
                            });

                            static IContainer BodyCell(IContainer c) =>
                                c.BorderBottom(1)
                                 .BorderColor(Colors.Grey.Lighten3)
                                 .PaddingVertical(3)
                                 .PaddingHorizontal(3);

                            void AddRow(AmortRow r)
                            {
                                table.Cell().Element(BodyCell).Text(r.N.ToString()).FontSize(8);
                                table.Cell().Element(BodyCell).Text(r.Date.ToString("dd/MM/yyyy")).FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Payment)).FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Interest)).FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Principal)).FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text(Money(r.Balance)).FontSize(8);
                            }

                            foreach (var r in head) AddRow(r);

                            if (schedule.Count > 24)
                            {
                                // fila separadora "..."
                                table.Cell().Element(BodyCell).Text("…").FontSize(8);
                                table.Cell().Element(BodyCell).Text("…").FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text("…").FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text("…").FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text("…").FontSize(8);
                                table.Cell().Element(BodyCell).AlignRight().Text("…").FontSize(8);

                                foreach (var r in tail) AddRow(r);
                            }
                            else
                            {
                                foreach (var r in tail) AddRow(r);
                            }
                        });

                        col.Item().PaddingTop(6)
                            .Text("Nota: Se muestra un resumen (primeras y últimas cuotas). Cronograma referencial sujeto a validaciones y costos adicionales.")
                            .FontSize(9).FontColor(Colors.Grey.Darken1);
                    }

                    col.Item().PaddingTop(10)
                        .Text("Nota: Esta cotización es referencial y está sujeta a validación.")
                        .FontColor(Colors.Grey.Darken1);
                });

                // ===== Footer (FIX: NO chaining después de Text) =====
                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Fondo Raíz • ").FontSize(9).FontColor(Colors.Grey.Darken2);
                    t.Span("Simulador de Crédito Hipotecario").FontSize(9).FontColor(Colors.Grey.Darken2);
                });
            });
        });

        return doc.GeneratePdf();
    }
}
