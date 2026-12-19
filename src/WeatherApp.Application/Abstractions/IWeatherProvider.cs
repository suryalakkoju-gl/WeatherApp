using WeatherApp.Domain;

namespace WeatherApp.Application.Abstractions;

/// <summary>
/// Port (Strategy): a source of daily weather values.
/// <para>
/// Open-Meteo is one implementation. A weather station, an IoT device or another API would be
/// another implementation registered under its own key — the query handler does not change
/// (Open/Closed principle). The caching decorator also implements this interface, so callers
/// cannot tell whether values came from the network or from disk (Liskov substitution).
/// </para>
/// </summary>
public interface IWeatherProvider
{
    /// <summary>Short, stable identifier for the provider, for example "open-meteo".</summary>
    string Name { get; }

    /// <summary>
    /// Gets daily min/max temperature and precipitation for one date and location.
    /// Expected failures (network, HTTP errors, no data) are returned as a <see cref="WeatherResult"/>, not thrown.
    /// </summary>
    Task<WeatherResult> GetDailyWeatherAsync(DateOnly date, GeoLocation location, CancellationToken cancellationToken);
}
