using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;
using WeatherApp.Domain;
using WeatherApp.Infrastructure.Providers;

namespace WeatherApp.Infrastructure.OpenMeteo;

/// <summary>
/// Adapter for the Open-Meteo Historical Weather API (<c>/v1/archive</c>).
/// <para>
/// Responsibilities: build the request, call the API asynchronously, and translate every possible
/// outcome into a <see cref="WeatherResult"/>:
/// <list type="bullet">
///   <item>200 with values → Success (values mapped to the domain <see cref="WeatherReading"/>).</item>
///   <item>200 with null/empty arrays, or a date missing from the response → NoData.</item>
///   <item>400 with a reason (for example "start_date is out of allowed range") → NoData with that reason.</item>
///   <item>Other HTTP errors, network failures, timeouts, malformed JSON → ApiError.</item>
/// </list>
/// Future dates and dates before the archive starts are answered locally without an HTTP call.
/// </para>
/// <para>
/// It is registered as a typed <see cref="HttpClient"/> (IHttpClientFactory manages connection pooling and DNS
/// refresh, avoiding socket exhaustion) with <c>RetryHandler</c> in its pipeline. Caching is NOT done here;
/// that is the job of <c>CachedWeatherProvider</c>, which wraps this class.
/// </para>
/// </summary>
public sealed class OpenMeteoWeatherProvider : IWeatherProvider
{
    private readonly HttpClient _httpClient;
    private readonly OpenMeteoOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OpenMeteoWeatherProvider> _logger;

    /// <summary>Creates the provider. The <see cref="HttpClient"/> is supplied by IHttpClientFactory.</summary>
    public OpenMeteoWeatherProvider(
        HttpClient httpClient,
        IOptions<OpenMeteoOptions> options,
        TimeProvider timeProvider,
        ILogger<OpenMeteoWeatherProvider> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => WeatherProviderKeys.OpenMeteo;

    /// <inheritdoc />
    public async Task<WeatherResult> GetDailyWeatherAsync(DateOnly date, GeoLocation location, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(location);

        // Cheap local checks first: no point calling the archive for days it cannot have.
        var todayUtc = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        if (date > todayUtc)
        {
            return WeatherResult.NoData($"{date:yyyy-MM-dd} is in the future; historical data is not available yet.");
        }

        if (date < _options.EarliestAvailableDate)
        {
            return WeatherResult.NoData(
                $"{date:yyyy-MM-dd} is before the earliest available archive date ({_options.EarliestAvailableDate:yyyy-MM-dd}).");
        }

        var url = OpenMeteoUrlBuilder.BuildDailyUrl(_options, location, date);
        _logger.LogInformation("Requesting Open-Meteo archive for {Date}", date);

        try
        {
            using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await HandleErrorResponseAsync(response, date, cancellationToken);
            }

            var body = await response.Content.ReadFromJsonAsync<OpenMeteoArchiveResponse>(cancellationToken);
            return MapToResult(body, date, location);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Open-Meteo could not be reached for {Date}", date);
            return WeatherResult.Failed($"The weather service could not be reached: {ex.Message}");
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "Open-Meteo timed out for {Date}", date);
            return WeatherResult.Failed(ex.Message);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout fired (the overall budget across retries).
            _logger.LogWarning(ex, "Open-Meteo request timed out for {Date}", date);
            return WeatherResult.Failed("The weather service did not respond in time.");
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Open-Meteo returned malformed JSON for {Date}", date);
            return WeatherResult.Failed("The weather service returned a response that could not be read.");
        }
    }

    /// <summary>
    /// Maps a non-success response. A 400 from the archive almost always means "this date is out of range"
    /// (for example, too recent), which is a data-availability problem, not an outage — so it becomes NoData.
    /// </summary>
    private async Task<WeatherResult> HandleErrorResponseAsync(HttpResponseMessage response, DateOnly date, CancellationToken cancellationToken)
    {
        var reason = await TryReadErrorReasonAsync(response, cancellationToken);
        var statusCode = (int)response.StatusCode;

        _logger.LogWarning("Open-Meteo returned HTTP {StatusCode} for {Date}: {Reason}", statusCode, date, reason ?? "(no reason)");

        if (response.StatusCode == HttpStatusCode.BadRequest && !string.IsNullOrWhiteSpace(reason))
        {
            return WeatherResult.NoData($"The weather service has no data for this date: {reason}");
        }

        var detail = string.IsNullOrWhiteSpace(reason) ? response.ReasonPhrase : reason;
        return WeatherResult.Failed($"The weather service returned HTTP {statusCode}: {detail}");
    }

    private static async Task<string?> TryReadErrorReasonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<OpenMeteoErrorResponse>(cancellationToken);
            return error?.Reason;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or HttpRequestException)
        {
            // The body was not Open-Meteo's JSON error format (for example an HTML error page from a proxy).
            return null;
        }
    }

    /// <summary>Translates Open-Meteo's parallel arrays into a domain reading for the requested date.</summary>
    private WeatherResult MapToResult(OpenMeteoArchiveResponse? body, DateOnly date, GeoLocation location)
    {
        var daily = body?.Daily;
        if (daily?.Time is not { Count: > 0 } times)
        {
            return WeatherResult.NoData("The weather service returned no daily data for this date.");
        }

        var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var index = times.IndexOf(key);
        if (index < 0)
        {
            return WeatherResult.NoData("The weather service response did not include this date.");
        }

        var reading = new WeatherReading(
            Date: date,
            Location: location,
            MinTemperature: ValueAt(daily.TemperatureMin, index),
            MaxTemperature: ValueAt(daily.TemperatureMax, index),
            Precipitation: ValueAt(daily.PrecipitationSum, index),
            TemperatureUnit: body!.DailyUnits?.TemperatureMax ?? (_options.TemperatureUnit == "fahrenheit" ? "°F" : "°C"),
            PrecipitationUnit: body.DailyUnits?.PrecipitationSum ?? _options.PrecipitationUnit,
            Source: Name,
            RetrievedAtUtc: _timeProvider.GetUtcNow());

        if (reading.HasNoValues)
        {
            // Typical for the last few days: the archive lists the date but has not filled in values yet.
            return WeatherResult.NoData("The weather service has no values for this date yet.");
        }

        return WeatherResult.Fetched(reading, reading.IsPartial ? WeatherResult.PartialDataMessage : null);
    }

    /// <summary>Safe array access: a missing array or a short array is treated as "no value".</summary>
    private static double? ValueAt(List<double?>? values, int index) =>
        values is not null && index < values.Count ? values[index] : null;
}
