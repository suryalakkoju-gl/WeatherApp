using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WeatherApp.Application.Abstractions;
using WeatherApp.Application.Caching;

namespace WeatherApp.Infrastructure.Providers;

/// <summary>Keys under which <see cref="IWeatherProvider"/> implementations are registered.</summary>
public static class WeatherProviderKeys
{
    /// <summary>The Open-Meteo Historical Weather API.</summary>
    public const string OpenMeteo = "open-meteo";

    // Future examples:
    // public const string WeatherStation = "weather-station";
    // public const string IotSensor = "iot-sensor";
}

/// <summary>
/// Factory built on .NET keyed services: looks up the provider registered under a key and wraps it in
/// <see cref="CachedWeatherProvider"/>. Every provider gets caching for free, and adding one is:
/// <code>
/// services.AddKeyedTransient&lt;IWeatherProvider, WeatherStationProvider&gt;("weather-station");
/// </code>
/// No existing class changes (Open/Closed principle).
/// </summary>
public sealed class WeatherProviderFactory : IWeatherProviderFactory
{
    private readonly IServiceProvider _services;
    private readonly IWeatherStore _store;
    private readonly ILoggerFactory _loggerFactory;

    /// <summary>Creates the factory.</summary>
    public WeatherProviderFactory(IServiceProvider services, IWeatherStore store, ILoggerFactory loggerFactory)
    {
        _services = services;
        _store = store;
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc />
    public IWeatherProvider Create(string providerKey)
    {
        var inner = _services.GetKeyedService<IWeatherProvider>(providerKey)
            ?? throw new InvalidOperationException(
                $"No weather provider is registered with the key '{providerKey}'. Check the Weather:Provider setting.");

        return new CachedWeatherProvider(inner, _store, _loggerFactory.CreateLogger<CachedWeatherProvider>());
    }
}
