using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;
using WeatherApp.Application.Options;
using WeatherApp.Domain;

namespace WeatherApp.Application.Queries;

/// <summary>
/// Use case / Facade for the whole flow:
/// read dates → parse each line → get weather for each valid date (cache first) → build one report.
/// <para>
/// The handler only talks to ports (interfaces). It does not know about files, HTTP or Open-Meteo,
/// which is what makes it easy to unit test and easy to extend (Dependency Inversion).
/// </para>
/// </summary>
public sealed class GetWeatherReportQueryHandler
{
    private readonly IDateSource _dateSource;
    private readonly IDateParser _dateParser;
    private readonly IWeatherProviderFactory _providerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly WeatherOptions _options;
    private readonly ILogger<GetWeatherReportQueryHandler> _logger;

    /// <summary>Creates the handler. All dependencies are injected.</summary>
    public GetWeatherReportQueryHandler(
        IDateSource dateSource,
        IDateParser dateParser,
        IWeatherProviderFactory providerFactory,
        TimeProvider timeProvider,
        IOptions<WeatherOptions> options,
        ILogger<GetWeatherReportQueryHandler> logger)
    {
        _dateSource = dateSource;
        _dateParser = dateParser;
        _providerFactory = providerFactory;
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Builds the report. One entry per non-blank, non-comment line, in file order.</summary>
    /// <exception cref="DateSourceUnavailableException">The date source cannot be read at all.</exception>
    public async Task<WeatherReport> HandleAsync(GetWeatherReportQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var location = new GeoLocation(_options.Location.Name, _options.Location.Latitude, _options.Location.Longitude);

        // 1. Read and parse. Blank lines and lines starting with '#' are ignored so the file can hold comments.
        var lines = await _dateSource.ReadLinesAsync(cancellationToken);
        var parsed = lines
            .Where(line => !string.IsNullOrWhiteSpace(line) && !line.TrimStart().StartsWith('#'))
            .Select(_dateParser.Parse)
            .ToList();

        foreach (var invalid in parsed.Where(p => !p.IsValid))
        {
            _logger.LogWarning("Invalid date in input: {RawInput}. {Error}", invalid.RawInput, invalid.Error);
        }

        // 2. Fetch weather once per distinct date (the same date written twice is fetched once),
        //    a few at a time so we do not flood the free API.
        var provider = _providerFactory.Create(_options.Provider);
        var distinctDates = parsed.Where(p => p.IsValid).Select(p => p.Date!.Value).Distinct().ToList();
        var results = new ConcurrentDictionary<DateOnly, WeatherResult>();

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism,
            CancellationToken = cancellationToken,
        };

        await Parallel.ForEachAsync(distinctDates, parallelOptions, async (date, token) =>
        {
            results[date] = await GetWeatherSafelyAsync(provider, date, location, token);
        });

        // 3. Build the report in the original file order.
        var entries = parsed
            .Select(p => p.IsValid
                ? WeatherEntry.FromResult(p.RawInput, p.Date!.Value, results[p.Date.Value])
                : WeatherEntry.ForInvalidDate(p))
            .ToList();

        return new WeatherReport(location, _timeProvider.GetUtcNow(), entries);
    }

    /// <summary>
    /// Last line of defence: providers should return results instead of throwing, but if one throws
    /// unexpectedly, only that date is marked as failed — the rest of the report is still returned.
    /// </summary>
    private async Task<WeatherResult> GetWeatherSafelyAsync(
        IWeatherProvider provider, DateOnly date, GeoLocation location, CancellationToken cancellationToken)
    {
        try
        {
            return await provider.GetDailyWeatherAsync(date, location, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Unexpected error getting weather for {Date} from {Provider}", date, provider.Name);
            return WeatherResult.Failed("An unexpected error occurred while getting weather for this date.");
        }
    }
}
