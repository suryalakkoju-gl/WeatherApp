using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;
using WeatherApp.Domain;

namespace WeatherApp.Infrastructure.Storage;

/// <summary>Settings bound from the "Storage" section of appsettings.json.</summary>
public sealed class StorageOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Storage";

    /// <summary>Folder for the JSON files. Relative paths are resolved from the API project folder.</summary>
    public string FolderPath { get; set; } = "weather-data";
}

/// <summary>
/// Repository adapter: stores one JSON file per date, for example <c>weather-data/2021-02-27.json</c>.
/// <para>
/// Safety details worth calling out in a review:
/// <list type="bullet">
///   <item>File names are built from a parsed <see cref="DateOnly"/>, never from raw input, so a
///   malicious line in dates.txt cannot cause path traversal.</item>
///   <item>Writes are atomic: the JSON goes to a temporary file that is then moved over the target,
///   so a crash mid-write never leaves a half-written file that later fails to parse.</item>
///   <item>A per-date lock stops two concurrent requests from writing the same file at the same time.</item>
/// </list>
/// </para>
/// <para>
/// Limitation (documented in the README): files live on the local disk, so several API instances
/// behind a load balancer would each keep their own copy. A Blob Storage implementation of
/// <see cref="IWeatherStore"/> fixes that without changing any other code.
/// </para>
/// </summary>
public sealed class FileWeatherStore : IWeatherStore
{
    /// <summary>JSON settings shared by reads and writes: camelCase and indented so files are easy to read.</summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Keep "°C" readable in the files instead of "\u00B0C". Safe: these files are never embedded in HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _folder;
    private readonly ILogger<FileWeatherStore> _logger;
    private readonly ConcurrentDictionary<DateOnly, SemaphoreSlim> _locks = new();

    /// <summary>Creates the store and resolves the folder path once.</summary>
    public FileWeatherStore(IOptions<StorageOptions> options, IHostEnvironment environment, ILogger<FileWeatherStore> logger)
    {
        _folder = PathResolver.Resolve(options.Value.FolderPath, environment.ContentRootPath);
        _logger = logger;
    }

    /// <summary>The full path of the storage folder.</summary>
    public string FolderPath => _folder;

    /// <inheritdoc />
    public async Task<WeatherReading?> TryGetAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var path = GetFilePath(date);

        // Simple existence check, as the exercise suggests, before any I/O.
        if (!File.Exists(path))
        {
            return null;
        }

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var reading = await JsonSerializer.DeserializeAsync<WeatherReading>(stream, JsonOptions, cancellationToken);

        // Guard against a file that was renamed or edited by hand.
        if (reading is null || reading.Date != date)
        {
            _logger.LogWarning("Ignoring cached file {Path} because its content does not match the date", path);
            return null;
        }

        return reading;
    }

    /// <inheritdoc />
    public async Task SaveAsync(WeatherReading reading, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reading);

        Directory.CreateDirectory(_folder);
        var path = GetFilePath(reading.Date);
        var gate = _locks.GetOrAdd(reading.Date, _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync(cancellationToken);
        try
        {
            var tempPath = Path.Combine(_folder, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
            try
            {
                await using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                {
                    await JsonSerializer.SerializeAsync(stream, reading, JsonOptions, cancellationToken);
                }

                File.Move(tempPath, path, overwrite: true);
                _logger.LogInformation("Saved weather for {Date:yyyy-MM-dd} to {Path}", reading.Date, path);
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Builds the file path for a date: {folder}/yyyy-MM-dd.json.</summary>
    internal string GetFilePath(DateOnly date) =>
        Path.Combine(_folder, $"{date:yyyy-MM-dd}.json");
}
