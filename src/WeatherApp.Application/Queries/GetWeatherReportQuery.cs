namespace WeatherApp.Application.Queries;

/// <summary>
/// CQRS-style query object: "give me the weather report for every date in the source".
/// <para>
/// It has no parameters today. It exists so the use case has a clear name and a single entry point,
/// and so parameters (location, date range, provider) can be added later without changing the
/// endpoint's signature.
/// </para>
/// </summary>
public sealed record GetWeatherReportQuery;
