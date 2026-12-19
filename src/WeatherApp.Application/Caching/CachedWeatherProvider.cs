using Microsoft.Extensions.Logging;
using WeatherApp.Application.Abstractions;
using WeatherApp.Domain;

namespace WeatherApp.Application.Caching;

/// <summary>
/// Decorator pattern: adds "check the local store first" (cache-aside) to ANY <see cref="IWeatherProvider"/>.
/// <para>
/// The real provider (Open-Meteo) stays focused on HTTP, and this class stays focused on caching.
/// Each can be tested on its own, and caching can be removed or replaced without touching the provider.
/// </para>
/// <para>
/// Rules:
/// <list type="number">
///   <item>If a reading for the date AND the same location is stored, return it — no HTTP call.</item>
///   <item>Otherwise call the inner provider.</item>
///   <item>Only successful results are stored. Errors and "no data" are NOT cached, so they are retried next time
///   (for example, a date that is too recent today will have data in a few days).</item>
///   <item>A broken cache never breaks the request: read/write failures are logged and the request continues.</item>
/// </list>
/// </para>
/// </summary>
public sealed class CachedWeatherProvider : IWeatherProvider
{
    // Two coordinates closer than this are treated as the same place (about 11 metres).
    private const double CoordinateTolerance = 0.0001;

    private readonly IWeatherProvider _inner;
    private readonly IWeatherStore _store;
    private readonly ILogger<CachedWeatherProvider> _logger;

    /// <summary>Wraps <paramref name="inner"/> with caching backed by <paramref name="store"/>.</summary>
    public CachedWeatherProvider(IWeatherProvider inner, IWeatherStore store, ILogger<CachedWeatherProvider> logger)
    {
        _inner = inner;
        _store = store;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => _inner.Name;

    /// <inheritdoc />
    public async Task<WeatherResult> GetDailyWeatherAsync(DateOnly date, GeoLocation location, CancellationToken cancellationToken)
    {
        var cached = await TryReadCacheAsync(date, cancellationToken);
        if (cached is not null && IsSameLocation(cached.Location, location))
        {
            _logger.LogDebug("Cache hit for {Date}", date);
            return WeatherResult.FromCache(cached, cached.IsPartial ? PartialDataMessage : null);
        }

        if (cached is not null)
        {
            // The file exists but belongs to another location (configuration changed): refresh it.
            _logger.LogInformation("Cached reading for {Date} is for another location; refetching", date);
        }

        var result = await _inner.GetDailyWeatherAsync(date, location, cancellationToken);

        if (result is { Status: WeatherStatus.Success, Reading: { } reading })
        {
            var saved = await TryWriteCacheAsync(reading, cancellationToken);
            if (!saved)
            {
                var note = result.Message is null ? CacheWriteFailedMessage : $"{result.Message} {CacheWriteFailedMessage}";
                return WeatherResult.Fetched(reading, note);
            }
        }

        return result;
    }

    /// <summary>Message attached when a reading has some missing values.</summary>
    internal const string PartialDataMessage = "Some values were missing in the provider response.";

    /// <summary>Message attached when a fetched reading could not be saved.</summary>
    internal const string CacheWriteFailedMessage = "The result could not be saved locally and will be fetched again next time.";

    private static bool IsSameLocation(GeoLocation a, GeoLocation b) =>
        Math.Abs(a.Latitude - b.Latitude) < CoordinateTolerance &&
        Math.Abs(a.Longitude - b.Longitude) < CoordinateTolerance;

    private async Task<WeatherReading?> TryReadCacheAsync(DateOnly date, CancellationToken cancellationToken)
    {
        try
        {
            return await _store.TryGetAsync(date, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A corrupt or unreadable file is treated as a cache miss.
            _logger.LogWarning(ex, "Could not read cached weather for {Date}; treating as a cache miss", date);
            return null;
        }
    }

    private async Task<bool> TryWriteCacheAsync(WeatherReading reading, CancellationToken cancellationToken)
    {
        try
        {
            await _store.SaveAsync(reading, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Could not save weather for {Date}", reading.Date);
            return false;
        }
    }
}
