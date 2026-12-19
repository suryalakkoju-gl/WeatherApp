// =====================================================================================
//  WeatherApp.Api — composition root
//
//  This file only wires things together. Each layer registers its own services:
//    • AddWeatherApplication    → use case, date parser, validated options
//    • AddWeatherInfrastructure → dates.txt reader, Open-Meteo HTTP client, JSON file store
//  Request flow:  GET /api/v1/weather → WeatherEndpoints → GetWeatherReportQueryHandler
//                 → IDateSource + IDateParser + IWeatherProvider (cached) → JSON report
// =====================================================================================

using System.Text.Json;
using System.Text.Json.Serialization;
using WeatherApp.Api.Endpoints;
using WeatherApp.Api.ExceptionHandling;
using WeatherApp.Application;
using WeatherApp.Infrastructure;

const string UiCorsPolicy = "ui";

var builder = WebApplication.CreateBuilder(args);

// ---- Services ----------------------------------------------------------------------

builder.Services.AddWeatherApplication(builder.Configuration);
builder.Services.AddWeatherInfrastructure(builder.Configuration);

// Consistent JSON: camelCase properties and enums as camelCase strings ("noData" instead of 3).
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

// Errors as RFC 7807 ProblemDetails, with a traceId so a UI error can be matched to a log line.
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks();

// CORS: only needed when the Angular dev server calls the API directly (the dev proxy avoids it).
// Allowed origins come from configuration, never "allow any origin".
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy(UiCorsPolicy, policy => policy.WithOrigins(allowedOrigins).WithMethods("GET").AllowAnyHeader()));

var app = builder.Build();

// ---- HTTP pipeline -----------------------------------------------------------------

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(UiCorsPolicy);

// If the Angular app has been built into wwwroot (npm run build), the API serves it at "/".
// This gives a single URL for reviewers; during development "ng serve" is used instead.
var uiIndexPath = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
if (File.Exists(uiIndexPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}
else
{
    app.MapGet("/", () => Results.Text(
        "WeatherApp API is running.\n\n" +
        "  Data:   GET /api/v1/weather  (alias: /api/weather)\n" +
        "  Health: GET /health\n\n" +
        "UI: run 'npm start' in ui/weather-ui and open http://localhost:4200,\n" +
        "or run 'npm run build' there to serve the UI from this address.\n"))
        .ExcludeFromDescription();
}

app.MapWeatherEndpoints();
app.MapHealthChecks("/health");

await app.RunAsync();

/// <summary>Exposed so integration tests can host the app with WebApplicationFactory.</summary>
public partial class Program;
