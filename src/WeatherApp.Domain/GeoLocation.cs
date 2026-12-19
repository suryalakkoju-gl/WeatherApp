namespace WeatherApp.Domain;

/// <summary>
/// A named point on the map. The exercise only uses Dallas, TX, but the location is
/// passed through every layer (instead of being hardcoded inside the HTTP client)
/// so more locations or devices can be added later without changing the core.
/// </summary>
/// <param name="Name">Display name, for example "Dallas, TX".</param>
/// <param name="Latitude">Latitude in decimal degrees.</param>
/// <param name="Longitude">Longitude in decimal degrees.</param>
public sealed record GeoLocation(string Name, double Latitude, double Longitude);
