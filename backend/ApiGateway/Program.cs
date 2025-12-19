using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

var builder = WebApplication.CreateBuilder(args);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// HttpClients hacia microservicios
builder.Services.AddHttpClient("ClientsService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5001");
});

builder.Services.AddHttpClient("QuotesService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5002");
});

builder.Services.AddHttpClient("QuotesReadService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5006");
});

// ✅ NotificationsService (para enviar PDF por correo)
builder.Services.AddHttpClient("NotificationsService", client =>
{
    client.BaseAddress = new Uri("http://localhost:5005");
});

// CORS para el frontend (Vite en 8080)
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithOrigins("http://localhost:8080");
    });
});

var app = builder.Build();

app.UseCors("Frontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Health
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "api-gateway" }));

// =================== HELPERS ===================

static async Task<IResult> ProxyResponse(HttpResponseMessage response)
{
    var content = await response.Content.ReadAsStringAsync();
    var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";

    return Results.Content(
        content,
        contentType: contentType,
        statusCode: (int)response.StatusCode
    );
}

// Clon seguro para evitar: "The node already has a parent"
static JsonNode? CloneNode(JsonNode? node)
{
    if (node is null) return null;
    return JsonNode.Parse(node.ToJsonString());
}

// ✅ Helpers para sacar PRIMITIVOS (evita reusar JsonNode con parent)
static string? AsString(JsonNode? n)
{
    if (n is null) return null;
    var s = n.ToString();
    return s.Trim().Trim('"');
}

static int? AsInt(JsonNode? n)
{
    if (n is null) return null;
    if (int.TryParse(AsString(n), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return v;
    return null;
}

static decimal? AsDecimal(JsonNode? n)
{
    if (n is null) return null;
    if (decimal.TryParse(AsString(n), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return v;
    return null;
}

static double? AsDouble(JsonNode? n)
{
    if (n is null) return null;
    if (double.TryParse(AsString(n), NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return v;
    return null;
}

static Guid? AsGuid(JsonNode? n)
{
    var s = AsString(n);
    if (string.IsNullOrWhiteSpace(s)) return null;
    if (Guid.TryParse(s, out var g)) return g;
    return null;
}

// ====================== CLIENTES ==========================

// Crear cliente (adapter fullName)
app.MapPost("/api/clients", async (IHttpClientFactory factory, HttpContext ctx) =>
{
    var client = factory.CreateClient("ClientsService");
    var payload = await ctx.Request.ReadFromJsonAsync<JsonObject>();

    if (payload is null) return Results.BadRequest("Invalid payload");

    var firstName = payload["firstName"]?.GetValue<string>() ?? "";
    var lastName = payload["lastName"]?.GetValue<string>() ?? "";
    payload["fullName"] = $"{firstName} {lastName}".Trim();

    var response = await client.PostAsJsonAsync("/clients", payload);
    return await ProxyResponse(response);
});

// Actualizar cliente
app.MapPut("/api/clients/{id:guid}", async (
    IHttpClientFactory factory,
    Guid id,
    HttpContext ctx) =>
{
    var client = factory.CreateClient("ClientsService");
    var payload = await ctx.Request.ReadFromJsonAsync<JsonObject>();

    if (payload is null) return Results.BadRequest("Invalid payload");

    var firstName = payload["firstName"]?.GetValue<string>() ?? "";
    var lastName = payload["lastName"]?.GetValue<string>() ?? "";
    payload["fullName"] = $"{firstName} {lastName}".Trim();

    var response = await client.PutAsJsonAsync($"/clients/{id}", payload);
    return await ProxyResponse(response);
});

// Obtener cliente
app.MapGet("/api/clients/{id:guid}", async (IHttpClientFactory factory, Guid id) =>
{
    var client = factory.CreateClient("ClientsService");
    var response = await client.GetAsync($"/clients/{id}");
    return await ProxyResponse(response);
});

// Propiedades
app.MapPost("/api/clients/{clientId:guid}/properties", async (
    IHttpClientFactory factory,
    Guid clientId,
    HttpContext ctx) =>
{
    var client = factory.CreateClient("ClientsService");
    var body = await ctx.Request.ReadFromJsonAsync<object>();
    var response = await client.PostAsJsonAsync($"/clients/{clientId}/properties", body);
    return await ProxyResponse(response);
});

app.MapGet("/api/clients/{clientId:guid}/properties", async (
    IHttpClientFactory factory,
    Guid clientId) =>
{
    var client = factory.CreateClient("ClientsService");
    var response = await client.GetAsync($"/clients/{clientId}/properties");
    return await ProxyResponse(response);
});

// ====================== COTIZACIONES ==========================

// Crear cotización
app.MapPost("/api/quotes", async (IHttpClientFactory factory, HttpContext ctx) =>
{
    var client = factory.CreateClient("QuotesService");
    var body = await ctx.Request.ReadFromJsonAsync<object>();
    var response = await client.PostAsJsonAsync("/quotes", body);
    return await ProxyResponse(response);
});

// ✅ HISTORIAL ENRIQUECIDO (incluye property)
app.MapGet("/api/quotes", async (IHttpClientFactory factory, HttpContext ctx) =>
{
    var clientIdStr = ctx.Request.Query["clientId"].ToString();
    if (!Guid.TryParse(clientIdStr, out var clientId))
        return Results.BadRequest(new { error = "clientId es requerido" });

    var quotesClient = factory.CreateClient("QuotesService");
    var clientsClient = factory.CreateClient("ClientsService");

    var quotesResp = await quotesClient.GetAsync($"/quotes?clientId={clientId}");
    if (!quotesResp.IsSuccessStatusCode)
        return await ProxyResponse(quotesResp);

    var quotesArr = JsonNode.Parse(await quotesResp.Content.ReadAsStringAsync()) as JsonArray;
    if (quotesArr is null) return Results.Problem("Quotes inválidas");

    // Traer propiedades una sola vez
    var propsResp = await clientsClient.GetAsync($"/clients/{clientId}/properties");
    var propsArr = propsResp.IsSuccessStatusCode
        ? JsonNode.Parse(await propsResp.Content.ReadAsStringAsync()) as JsonArray
        : null;

    var propsById = new Dictionary<Guid, JsonObject>();
    if (propsArr != null)
    {
        foreach (var p in propsArr)
        {
            if (p is JsonObject po &&
                po["id"] != null &&
                Guid.TryParse(po["id"]!.ToString(), out var pid))
            {
                propsById[pid] = po;
            }
        }
    }

    foreach (var q in quotesArr)
    {
        if (q is not JsonObject qo) continue;
        if (!Guid.TryParse(qo["propertyId"]?.ToString(), out var pid)) continue;

        qo["property"] = propsById.TryGetValue(pid, out var prop)
            ? CloneNode(prop)
            : null;
    }

    return Results.Json(quotesArr);
});

// Detalle de cotización enriquecido (client + property)
app.MapGet("/api/quotes/{id:guid}", async (IHttpClientFactory factory, Guid id) =>
{
    var quotesClient = factory.CreateClient("QuotesService");
    var clientsClient = factory.CreateClient("ClientsService");

    var quoteResp = await quotesClient.GetAsync($"/quotes/{id}");
    if (!quoteResp.IsSuccessStatusCode)
        return await ProxyResponse(quoteResp);

    var quote = JsonNode.Parse(await quoteResp.Content.ReadAsStringAsync())!.AsObject();

    var clientIdStr = quote["clientId"]?.ToString();
    var propertyIdStr = quote["propertyId"]?.ToString();

    if (!Guid.TryParse(clientIdStr, out var clientId))
        return Results.Problem("clientId inválido en quote");

    if (!Guid.TryParse(propertyIdStr, out var propertyId))
        return Results.Problem("propertyId inválido en quote");

    var clientResp = await clientsClient.GetAsync($"/clients/{clientId}");
    if (clientResp.IsSuccessStatusCode)
        quote["client"] = CloneNode(JsonNode.Parse(await clientResp.Content.ReadAsStringAsync()));

    var propsResp = await clientsClient.GetAsync($"/clients/{clientId}/properties");
    if (propsResp.IsSuccessStatusCode)
    {
        var props = JsonNode.Parse(await propsResp.Content.ReadAsStringAsync()) as JsonArray;
        if (props != null)
        {
            foreach (var p in props)
            {
                if (p is JsonObject po &&
                    Guid.TryParse(po["id"]?.ToString(), out var pid) &&
                    pid == propertyId)
                {
                    quote["property"] = CloneNode(po);
                    break;
                }
            }
        }
    }

    return Results.Json(quote);
});

// Eventos de la saga
app.MapGet("/api/quotes/{id:guid}/events", async (IHttpClientFactory factory, Guid id) =>
{
    var client = factory.CreateClient("QuotesService");
    var response = await client.GetAsync($"/quotes/{id}/events");
    return await ProxyResponse(response);
});

// ======================================================
// ✅ Enviar cotización por correo (PDF)
// POST /api/quotes/{id}/send-email
// Body esperado (FRONTEND): { "toEmail": "destino@..." }
// El gateway arma QuoteForPdf y lo manda a Notifications.
// ======================================================
app.MapPost("/api/quotes/{id:guid}/send-email", async (
    Guid id,
    IHttpClientFactory factory,
    HttpContext ctx
) =>
{
    var payload = await ctx.Request.ReadFromJsonAsync<JsonObject>();
    if (payload is null)
        return Results.BadRequest(new { error = "Body requerido" });

    var toEmail = AsString(payload["toEmail"]);
    if (string.IsNullOrWhiteSpace(toEmail))
        return Results.BadRequest(new { error = "toEmail es requerido" });

    var quotesClient = factory.CreateClient("QuotesService");
    var clientsClient = factory.CreateClient("ClientsService");

    var quoteResp = await quotesClient.GetAsync($"/quotes/{id}");
    if (!quoteResp.IsSuccessStatusCode)
        return await ProxyResponse(quoteResp);

    var quote = JsonNode.Parse(await quoteResp.Content.ReadAsStringAsync())!.AsObject();

    var status = AsString(quote["status"]) ?? "";

    // ✅ Solo permitir si COMPLETED
    if (!string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
        return Results.BadRequest(new { error = "Solo se puede enviar por correo cuando la cotización está COMPLETED" });

    var clientId = AsGuid(quote["clientId"]);
    var propertyId = AsGuid(quote["propertyId"]);

    if (clientId is null) return Results.Problem("clientId inválido en quote");
    if (propertyId is null) return Results.Problem("propertyId inválido en quote");

    JsonObject? clientObj = null;
    var clientResp = await clientsClient.GetAsync($"/clients/{clientId}");
    if (clientResp.IsSuccessStatusCode)
        clientObj = JsonNode.Parse(await clientResp.Content.ReadAsStringAsync())?.AsObject();

    JsonObject? propertyObj = null;
    var propsResp = await clientsClient.GetAsync($"/clients/{clientId}/properties");
    if (propsResp.IsSuccessStatusCode)
    {
        var props = JsonNode.Parse(await propsResp.Content.ReadAsStringAsync()) as JsonArray;
        if (props != null)
        {
            foreach (var p in props)
            {
                if (p is JsonObject po &&
                    AsGuid(po["id"]) == propertyId)
                {
                    propertyObj = po; // ojo: NO la insertamos como node, solo leemos valores
                    break;
                }
            }
        }
    }

    // ✅ Armar QuoteForPdf SOLO con PRIMITIVOS (evita "node already has parent")
    var firstName = AsString(clientObj?["firstName"]);
    var lastName = AsString(clientObj?["lastName"]);
    var fullName = AsString(clientObj?["fullName"]);
    var clientFullName = !string.IsNullOrWhiteSpace(fullName)
        ? fullName
        : $"{firstName} {lastName}".Trim();

    var quoteForPdf = new JsonObject
    {
        ["quoteId"] = AsString(quote["id"]),
        ["status"] = status,
        ["amount"] = AsDecimal(quote["amount"]),
        ["termYears"] = AsInt(quote["termYears"]),
        ["currency"] = AsString(quote["currency"]) ?? "PEN",
        ["rateType"] = AsString(quote["rateType"]) ?? "FIXED",

        ["interestRate"] = AsDouble(quote["interestRate"]),
        ["tcea"] = AsDouble(quote["tcea"]),
        ["monthlyPayment"] = AsDouble(quote["monthlyPayment"]),
        ["riskScore"] = AsDouble(quote["riskScore"]),
        ["riskSegment"] = AsString(quote["riskSegment"]),

        // Enriquecido - client
        ["clientFullName"] = string.IsNullOrWhiteSpace(clientFullName) ? null : clientFullName,
        ["clientDocumentId"] = AsString(clientObj?["documentId"]),
        ["clientMonthlyIncome"] = AsDecimal(clientObj?["monthlyIncome"]),

        // Enriquecido - property
        ["propertyAlias"] = AsString(propertyObj?["alias"]),
        ["propertyCity"] = AsString(propertyObj?["city"]),
        ["propertyCountry"] = AsString(propertyObj?["country"]),
        ["propertyValue"] = AsDecimal(propertyObj?["value"]),

        // LTV
        ["ltv"] = AsDouble(quote["ltv"])
    };

    var reqToNotifications = new JsonObject
    {
        ["toEmail"] = toEmail,
        ["quote"] = quoteForPdf
    };

    var notificationsClient = factory.CreateClient("NotificationsService");
    var response = await notificationsClient.PostAsJsonAsync(
        "/internal/notifications/send-quote-pdf",
        reqToNotifications
    );

    return await ProxyResponse(response);
});

app.Run();
