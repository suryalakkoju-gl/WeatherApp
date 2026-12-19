using WeatherApp.Domain;

namespace WeatherApp.Application.Abstractions;

/// <summary>
/// Port (Repository): persists weather readings so the same date is not fetched twice.
/// <para>
/// The exercise stores one JSON file per date (<c>FileWeatherStore</c>). Moving to Azure Blob Storage,
/// Cosmos DB or Redis — needed once the API runs on more than one server — only means adding
/// another implementation of this interface.
/// </para>
/// </summary>
public interface IWeatherStore
{
    /// <summary>Returns the stored reading for the date, or null when nothing is stored yet.</summary>
    Task<WeatherReading?> TryGetAsync(DateOnly date, CancellationToken cancellationToken);

    /// <summary>Saves (or overwrites) the reading for its date.</summary>
    Task SaveAsync(WeatherReading reading, CancellationToken cancellationToken);
}
