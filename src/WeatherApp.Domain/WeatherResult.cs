namespace WeatherApp.Domain;

/// <summary>
/// Result pattern for "get weather for one date".
/// <para>
/// Providers never throw for expected problems (no data, HTTP errors, timeouts). They return
/// a <see cref="WeatherResult"/> instead, which keeps error handling explicit and means one bad
/// date can never break the whole response.
/// </para>
/// </summary>
public sealed record WeatherResult
{
    private WeatherResult(WeatherStatus status, WeatherReading? reading, string? message)
    {
        Status = status;
        Reading = reading;
        Message = message;
    }

    /// <summary>Note attached when a reading has some (but not all) values missing.</summary>
    public const string PartialDataMessage = "Some values were missing in the provider response.";

    /// <summary>The outcome. Never <see cref="WeatherStatus.InvalidDate"/> (that is decided before a provider is called).</summary>
    public WeatherStatus Status { get; }

    /// <summary>The weather values when <see cref="Status"/> is Success or Cached; otherwise null.</summary>
    public WeatherReading? Reading { get; }

    /// <summary>Human-readable detail (an error reason, or a note such as "some values missing").</summary>
    public string? Message { get; }

    /// <summary>True when <see cref="Reading"/> holds usable values.</summary>
    public bool HasReading => Reading is not null;

    /// <summary>Values freshly fetched from the provider.</summary>
    public static WeatherResult Fetched(WeatherReading reading, string? message = null) =>
        new(WeatherStatus.Success, reading, message);

    /// <summary>Values loaded from the local cache.</summary>
    public static WeatherResult FromCache(WeatherReading reading, string? message = null) =>
        new(WeatherStatus.Cached, reading, message);

    /// <summary>The provider answered, but has no data for this date.</summary>
    public static WeatherResult NoData(string message) =>
        new(WeatherStatus.NoData, null, message);

    /// <summary>The provider could not be reached or returned an error.</summary>
    public static WeatherResult Failed(string message) =>
        new(WeatherStatus.ApiError, null, message);
}
