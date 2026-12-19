using System.ComponentModel.DataAnnotations;

namespace WeatherApp.Application.Options;

/// <summary>
/// Options pattern: settings bound from the "Weather" section of appsettings.json.
/// Validated at startup, so a bad configuration fails fast instead of on the first request.
/// </summary>
public sealed class WeatherOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Weather";

    /// <summary>Key of the <c>IWeatherProvider</c> to use (see <c>WeatherProviderKeys</c> in Infrastructure).</summary>
    [Required]
    public string Provider { get; set; } = "open-meteo";

    /// <summary>How many dates are fetched in parallel. Keeps us polite to the free API.</summary>
    [Range(1, 16)]
    public int MaxDegreeOfParallelism { get; set; } = 4;

    /// <summary>The location to fetch weather for (Dallas, TX in this exercise).</summary>
    [Required]
    public LocationOptions Location { get; set; } = new();
}

/// <summary>A location as it appears in configuration.</summary>
public sealed class LocationOptions
{
    /// <summary>Display name, for example "Dallas, TX".</summary>
    [Required]
    public string Name { get; set; } = "Dallas, TX";

    /// <summary>Latitude in decimal degrees.</summary>
    [Range(-90, 90)]
    public double Latitude { get; set; } = 32.78;

    /// <summary>Longitude in decimal degrees.</summary>
    [Range(-180, 180)]
    public double Longitude { get; set; } = -96.8;
}
