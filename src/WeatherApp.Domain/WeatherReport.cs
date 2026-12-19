namespace WeatherApp.Domain;

/// <summary>
/// The aggregated result returned by <c>GET /api/v1/weather</c>.
/// </summary>
/// <param name="Location">The location all entries refer to.</param>
/// <param name="GeneratedAtUtc">When this report was produced.</param>
/// <param name="Entries">One entry per line of dates.txt, in file order.</param>
public sealed record WeatherReport(
    GeoLocation Location,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<WeatherEntry> Entries)
{
    /// <summary>How many entries have usable weather values (fetched or cached).</summary>
    public int SuccessCount => Entries.Count(e => e.Status is WeatherStatus.Success or WeatherStatus.Cached);

    /// <summary>How many entries ended in an error, invalid date or no data.</summary>
    public int ProblemCount => Entries.Count - SuccessCount;
}
