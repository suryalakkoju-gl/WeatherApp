using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WeatherApp.Application.Abstractions;
using WeatherApp.Application.Options;
using WeatherApp.Application.Parsing;
using WeatherApp.Application.Queries;

namespace WeatherApp.Application;

/// <summary>
/// Registers the application layer (use cases, parser, options) with the DI container.
/// Each layer owns its own registrations, so Program.cs stays short.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Adds application services and validated options.</summary>
    public static IServiceCollection AddWeatherApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<WeatherOptions>()
            .Bind(configuration.GetSection(WeatherOptions.SectionName))
            .ValidateDataAnnotations()
            // DataAnnotations does not walk into nested objects, so the location is checked explicitly.
            .Validate(
                o => o.Location is { } l
                     && !string.IsNullOrWhiteSpace(l.Name)
                     && l.Latitude is >= -90 and <= 90
                     && l.Longitude is >= -180 and <= 180,
                "Weather:Location must have a Name, a Latitude between -90 and 90 and a Longitude between -180 and 180.")
            .ValidateOnStart();

        services.AddOptions<DateParsingOptions>()
            .Bind(configuration.GetSection(DateParsingOptions.SectionName));

        // TimeProvider instead of DateTime.UtcNow so time-dependent logic can be unit tested.
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<IDateParser, DateParser>();
        services.AddScoped<GetWeatherReportQueryHandler>();

        return services;
    }
}
