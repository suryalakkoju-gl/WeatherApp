using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;
using WeatherApp.Infrastructure.DateSources;
using WeatherApp.Infrastructure.Http;
using WeatherApp.Infrastructure.OpenMeteo;
using WeatherApp.Infrastructure.Providers;
using WeatherApp.Infrastructure.Storage;

namespace WeatherApp.Infrastructure;

/// <summary>Registers the infrastructure adapters with the DI container.</summary>
public static class DependencyInjection
{
    /// <summary>Adds the date source, file store, Open-Meteo client (with retries) and the provider factory.</summary>
    public static IServiceCollection AddWeatherInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DateSourceOptions>().Bind(configuration.GetSection(DateSourceOptions.SectionName));
        services.AddOptions<StorageOptions>().Bind(configuration.GetSection(StorageOptions.SectionName));
        services.AddOptions<HttpResilienceOptions>().Bind(configuration.GetSection(HttpResilienceOptions.SectionName));
        services.AddOptions<OpenMeteoOptions>()
            .Bind(configuration.GetSection(OpenMeteoOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Adapters for the ports defined in the Application layer.
        services.AddSingleton<IDateSource, FileDateSource>();
        services.AddSingleton<IWeatherStore, FileWeatherStore>(); // singleton: owns the per-date write locks
        services.AddScoped<IWeatherProviderFactory, WeatherProviderFactory>();

        // Typed HttpClient for Open-Meteo with the retry handler in its outgoing pipeline.
        services.AddTransient<RetryHandler>();
        services.AddHttpClient<OpenMeteoWeatherProvider>((sp, client) =>
            {
                var openMeteo = sp.GetRequiredService<IOptions<OpenMeteoOptions>>().Value;
                var resilience = sp.GetRequiredService<IOptions<HttpResilienceOptions>>().Value;

                client.BaseAddress = new Uri(openMeteo.BaseUrl.EndsWith('/') ? openMeteo.BaseUrl : openMeteo.BaseUrl + "/");
                client.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherApp-CodingExercise/1.0");

                // Overall budget across all attempts and backoff delays; each attempt has its own shorter timeout.
                var attempts = Math.Max(0, resilience.MaxRetries) + 1;
                client.Timeout = TimeSpan.FromSeconds((Math.Max(1, resilience.AttemptTimeoutSeconds) * attempts) + 10);
            })
            .AddHttpMessageHandler<RetryHandler>();

        // Keyed registration: the factory resolves providers by the key in Weather:Provider.
        services.AddKeyedTransient<IWeatherProvider>(
            WeatherProviderKeys.OpenMeteo,
            (sp, _) => sp.GetRequiredService<OpenMeteoWeatherProvider>());

        return services;
    }
}
