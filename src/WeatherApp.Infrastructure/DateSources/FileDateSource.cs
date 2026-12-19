using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;

namespace WeatherApp.Infrastructure.DateSources;

/// <summary>Settings bound from the "DateSource" section of appsettings.json.</summary>
public sealed class DateSourceOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "DateSource";

    /// <summary>Path to the input file. Relative paths are resolved from the API project folder.</summary>
    public string FilePath { get; set; } = "dates.txt";
}

/// <summary>
/// Adapter: reads input dates from a text file, one date per line.
/// It only reads lines; parsing and validation are the parser's job (Single Responsibility).
/// </summary>
public sealed class FileDateSource : IDateSource
{
    private readonly string _filePath;
    private readonly ILogger<FileDateSource> _logger;

    /// <summary>Creates the source and resolves the configured file path once.</summary>
    public FileDateSource(IOptions<DateSourceOptions> options, IHostEnvironment environment, ILogger<FileDateSource> logger)
    {
        _filePath = PathResolver.ResolveExistingFile(options.Value.FilePath, environment.ContentRootPath);
        _logger = logger;
    }

    /// <summary>The full path being read (useful in logs and tests).</summary>
    public string FilePath => _filePath;

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            throw new DateSourceUnavailableException($"The input file was not found: {_filePath}");
        }

        try
        {
            // ReadAllLinesAsync detects and strips a UTF-8 byte order mark automatically.
            var lines = await File.ReadAllLinesAsync(_filePath, cancellationToken);
            _logger.LogInformation("Read {Count} lines from {Path}", lines.Length, _filePath);
            return lines;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new DateSourceUnavailableException($"The input file could not be read: {_filePath}", ex);
        }
    }
}
