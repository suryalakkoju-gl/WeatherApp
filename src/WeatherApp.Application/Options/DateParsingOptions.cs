namespace WeatherApp.Application.Options;

/// <summary>
/// Settings bound from the "DateParsing" section of appsettings.json.
/// </summary>
public sealed class DateParsingOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "DateParsing";

    /// <summary>
    /// Formats used when appsettings.json does not list any.
    /// Covers every format in the exercise's dates.txt plus a few close variants
    /// (single-digit month/day, and ISO so already-normalized input also works).
    /// </summary>
    public static readonly IReadOnlyList<string> DefaultFormats =
    [
        "MM/dd/yyyy",    // 02/27/2021
        "M/d/yyyy",      // 2/7/2021
        "MMMM d, yyyy",  // June 2, 2022
        "MMMM dd, yyyy", // June 02, 2022
        "MMM d, yyyy",   // Jun 2, 2022
        "MMM-dd-yyyy",   // Jul-13-2020
        "MMM-d-yyyy",    // Jul-3-2020
        "yyyy-MM-dd",    // 2020-07-13 (ISO)
    ];

    /// <summary>
    /// Formats from configuration. Deliberately has no default items: the configuration binder
    /// appends to collections that already contain items, which would silently merge
    /// configured formats with the defaults. Empty means "use <see cref="DefaultFormats"/>".
    /// </summary>
    public List<string> AcceptedFormats { get; set; } = [];
}
