namespace WeatherApp.Application.Abstractions;

/// <summary>
/// Factory: resolves the configured <see cref="IWeatherProvider"/> by key and returns it
/// already wrapped in the caching decorator.
/// <para>
/// Adding a new data source or device type = write a new <see cref="IWeatherProvider"/>,
/// register it under a new key, and set <c>Weather:Provider</c> in configuration.
/// </para>
/// </summary>
public interface IWeatherProviderFactory
{
    /// <summary>Returns the provider registered under <paramref name="providerKey"/>, decorated with caching.</summary>
    /// <exception cref="InvalidOperationException">No provider is registered under the key.</exception>
    IWeatherProvider Create(string providerKey);
}
