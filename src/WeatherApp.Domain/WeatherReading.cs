using System.Text.Json.Serialization;

namespace WeatherApp.Domain;

/// <summary>
/// Provider-independent daily weather for one date and location.
/// <para>
/// Every provider adapter (Open-Meteo today, a weather station or IoT device tomorrow)
/// maps its own response format into this record. The rest of the system only ever
/// sees this shape — that is what keeps the core decoupled from any single data source.
/// </para>
/// <para>This is also the exact shape written to <c>weather-data/yyyy-MM-dd.json</c>.</para>
/// </summary>
/// <param name="Date">The calendar date the values belong to.</param>
/// <param name="Location">Where the values were measured.</param>
/// <param name="MinTemperature">Daily minimum temperature, or null if the provider had no value.</param>
/// <param name="MaxTemperature">Daily maximum temperature, or null if the provider had no value.</param>
/// <param name="Precipitation">Daily precipitation sum, or null if the provider had no value.</param>
/// <param name="TemperatureUnit">Unit reported by the provider, for example "°C".</param>
/// <param name="PrecipitationUnit">Unit reported by the provider, for example "mm".</param>
/// <param name="Source">Which provider produced the values, for example "open-meteo".</param>
/// <param name="RetrievedAtUtc">When the values were fetched from the provider.</param>
public sealed record WeatherReading(
    DateOnly Date,
    GeoLocation Location,
    double? MinTemperature,
    double? MaxTemperature,
    double? Precipitation,
    string TemperatureUnit,
    string PrecipitationUnit,
    string Source,
    DateTimeOffset RetrievedAtUtc)
{
    /// <summary>True when the provider returned no usable values at all for this date.</summary>
    [JsonIgnore]
    public bool HasNoValues => MinTemperature is null && MaxTemperature is null && Precipitation is null;

    /// <summary>True when at least one value (but not all of them) is missing.</summary>
    [JsonIgnore]
    public bool IsPartial => !HasNoValues && (MinTemperature is null || MaxTemperature is null || Precipitation is null);
}
