using System.ComponentModel.DataAnnotations;

namespace WeatherApp.Infrastructure.OpenMeteo;

/// <summary>
/// Settings bound from the "OpenMeteo" section of appsettings.json.
/// No API key is needed for Open-Meteo; if a provider ever needs one, it belongs in
/// user-secrets or Key Vault, never in appsettings.json or source control.
/// </summary>
public sealed class OpenMeteoOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "OpenMeteo";

    /// <summary>Base address of the historical (archive) API.</summary>
    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://archive-api.open-meteo.com/";

    /// <summary>Path of the archive endpoint, relative to <see cref="BaseUrl"/>.</summary>
    [Required]
    public string ArchivePath { get; set; } = "v1/archive";

    /// <summary>
    /// Timezone used to define "a day". "auto" lets Open-Meteo use the location's own timezone,
    /// so the daily min/max are for the local Dallas day, not the UTC day.
    /// </summary>
    [Required]
    public string Timezone { get; set; } = "auto";

    /// <summary>"celsius" or "fahrenheit".</summary>
    [RegularExpression("^(celsius|fahrenheit)$")]
    public string TemperatureUnit { get; set; } = "celsius";

    /// <summary>"mm" or "inch".</summary>
    [RegularExpression("^(mm|inch)$")]
    public string PrecipitationUnit { get; set; } = "mm";

    /// <summary>Earliest date the archive has data for. Earlier dates are answered as "no data" without a call.</summary>
    public DateOnly EarliestAvailableDate { get; set; } = new(1940, 1, 1);
}
