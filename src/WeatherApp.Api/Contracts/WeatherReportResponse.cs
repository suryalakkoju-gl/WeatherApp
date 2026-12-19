using WeatherApp.Domain;

namespace WeatherApp.Api.Contracts;

/// <summary>
/// Public JSON contract of <c>GET /api/v1/weather</c>.
/// <para>
/// Kept separate from the domain records on purpose: the API shape can stay stable (or be versioned)
/// while the domain evolves, and nothing internal leaks to clients by accident.
/// </para>
/// </summary>
/// <param name="Location">The location every item refers to.</param>
/// <param name="GeneratedAtUtc">When the report was produced (UTC).</param>
/// <param name="Summary">Counts, so a client can show "3 of 4 dates loaded" without looping.</param>
/// <param name="Items">One item per line of dates.txt, in file order.</param>
public sealed record WeatherReportResponse(
    LocationResponse Location,
    DateTimeOffset GeneratedAtUtc,
    SummaryResponse Summary,
    IReadOnlyList<WeatherItemResponse> Items)
{
    /// <summary>Maps the domain report to the public contract.</summary>
    public static WeatherReportResponse FromDomain(WeatherReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return new WeatherReportResponse(
            new LocationResponse(report.Location.Name, report.Location.Latitude, report.Location.Longitude),
            report.GeneratedAtUtc,
            new SummaryResponse(report.Entries.Count, report.SuccessCount, report.ProblemCount),
            report.Entries.Select(WeatherItemResponse.FromDomain).ToList());
    }
}

/// <summary>Location in the response.</summary>
/// <param name="Name">Display name.</param>
/// <param name="Latitude">Latitude in decimal degrees.</param>
/// <param name="Longitude">Longitude in decimal degrees.</param>
public sealed record LocationResponse(string Name, double Latitude, double Longitude);

/// <summary>Counts for the whole report.</summary>
/// <param name="Total">Number of items.</param>
/// <param name="Succeeded">Items with weather values (fetched or cached).</param>
/// <param name="Failed">Items with an invalid date, no data or an error.</param>
public sealed record SummaryResponse(int Total, int Succeeded, int Failed);

/// <summary>One row of the report.</summary>
/// <param name="RawInput">The original line from dates.txt.</param>
/// <param name="Date">Normalized ISO date (yyyy-MM-dd), or null when the input was invalid.</param>
/// <param name="MinTemperature">Daily minimum temperature.</param>
/// <param name="MaxTemperature">Daily maximum temperature.</param>
/// <param name="Precipitation">Daily precipitation sum.</param>
/// <param name="TemperatureUnit">Unit of the temperatures, for example "°C".</param>
/// <param name="PrecipitationUnit">Unit of the precipitation, for example "mm".</param>
/// <param name="Status">success | cached | invalidDate | noData | apiError.</param>
/// <param name="Message">Error or informational detail, if any.</param>
public sealed record WeatherItemResponse(
    string RawInput,
    string? Date,
    double? MinTemperature,
    double? MaxTemperature,
    double? Precipitation,
    string? TemperatureUnit,
    string? PrecipitationUnit,
    WeatherStatus Status,
    string? Message)
{
    /// <summary>Maps one domain entry to the public contract.</summary>
    public static WeatherItemResponse FromDomain(WeatherEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return new WeatherItemResponse(
            entry.RawInput,
            entry.Date?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            entry.MinTemperature,
            entry.MaxTemperature,
            entry.Precipitation,
            entry.TemperatureUnit,
            entry.PrecipitationUnit,
            entry.Status,
            entry.Message);
    }
}
