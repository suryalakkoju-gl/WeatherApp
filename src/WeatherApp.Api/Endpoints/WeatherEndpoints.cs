using Microsoft.AspNetCore.Http.HttpResults;
using WeatherApp.Api.Contracts;
using WeatherApp.Application.Queries;

namespace WeatherApp.Api.Endpoints;

/// <summary>
/// Minimal API endpoints for weather. The endpoint is deliberately thin: it calls one use case
/// and maps the result. All logic lives in the Application layer, so a GraphQL or gRPC endpoint
/// could call the same handler later.
/// </summary>
public static class WeatherEndpoints
{
    /// <summary>Maps <c>GET /api/v1/weather</c> and the unversioned alias <c>GET /api/weather</c> from the exercise.</summary>
    public static IEndpointRouteBuilder MapWeatherEndpoints(this IEndpointRouteBuilder app)
    {
        // Versioned route: new device clients can get /api/v2 later without breaking existing ones.
        var v1 = app.MapGroup("/api/v1/weather").WithTags("Weather");
        v1.MapGet("/", GetWeatherReportAsync)
            .WithName("GetWeatherReport")
            .WithSummary("Weather for every date in dates.txt (one item per line, including invalid dates).");

        // The exact route used as an example in the exercise PDF.
        app.MapGet("/api/weather", GetWeatherReportAsync)
            .WithName("GetWeatherReportUnversioned")
            .WithTags("Weather");

        return app;
    }

    /// <summary>
    /// Returns 200 with the report. Per-date problems (invalid date, no data, provider error) are reported
    /// inside the items, not as HTTP errors, because the request as a whole succeeded. Only a failure of the
    /// whole request (for example dates.txt missing) becomes a 500 ProblemDetails, via the global exception handler.
    /// </summary>
    internal static async Task<Ok<WeatherReportResponse>> GetWeatherReportAsync(
        GetWeatherReportQueryHandler handler,
        CancellationToken cancellationToken)
    {
        var report = await handler.HandleAsync(new GetWeatherReportQuery(), cancellationToken);
        return TypedResults.Ok(WeatherReportResponse.FromDomain(report));
    }
}
