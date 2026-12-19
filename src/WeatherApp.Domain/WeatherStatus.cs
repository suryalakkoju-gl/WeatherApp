namespace WeatherApp.Domain;

/// <summary>
/// The outcome for a single line of dates.txt.
/// Every input line produces exactly one entry with one of these statuses,
/// so the API response is always complete and the UI can explain every row.
/// </summary>
public enum WeatherStatus
{
    /// <summary>Weather was fetched from the provider (Open-Meteo) during this request and saved locally.</summary>
    Success,

    /// <summary>Weather was served from the local weather-data folder; no HTTP call was made.</summary>
    Cached,

    /// <summary>The line in dates.txt could not be parsed into a real calendar date (for example "April 31, 2022").</summary>
    InvalidDate,

    /// <summary>The date is valid, but the provider has no data for it (future date, too recent, or empty values).</summary>
    NoData,

    /// <summary>The provider could not be reached or returned an error after retries.</summary>
    ApiError,
}
