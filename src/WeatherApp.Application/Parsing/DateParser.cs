using System.Globalization;
using Microsoft.Extensions.Options;
using WeatherApp.Application.Abstractions;
using WeatherApp.Application.Options;
using WeatherApp.Domain;

namespace WeatherApp.Application.Parsing;

/// <summary>
/// Strict, culture-independent date parser driven by a list of exact formats.
/// <para>
/// Why <c>TryParseExact</c> and not <c>DateTime.Parse</c>:
/// <list type="bullet">
///   <item><c>Parse</c> guesses the format and depends on the server's culture ("02/03/2021" is
///   February 3rd in the US and March 2nd in the UK). Exact formats plus <see cref="CultureInfo.InvariantCulture"/>
///   give the same answer on every machine.</item>
///   <item><c>TryParseExact</c> validates the calendar, so impossible dates such as "April 31, 2022"
///   or "02/29/2021" are rejected without any hand-written month/day rules.</item>
///   <item>It never throws, so one bad line cannot crash the request.</item>
/// </list>
/// </para>
/// <para>A new input format is a configuration change (<c>DateParsing:AcceptedFormats</c>), not a code change.</para>
/// </summary>
public sealed class DateParser : IDateParser
{
    // Characters that people commonly paste in front of list items (the exercise PDF shows bullets).
    private static readonly char[] LeadingBulletCharacters = ['\u2022', '*', '\u00B7'];

    private readonly string[] _formats;

    /// <summary>Creates the parser using configured formats, or the defaults when none are configured.</summary>
    public DateParser(IOptions<DateParsingOptions> options)
    {
        var configured = options.Value.AcceptedFormats
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim())
            .ToArray();

        _formats = configured.Length > 0 ? configured : [.. DateParsingOptions.DefaultFormats];
    }

    /// <summary>The formats this parser accepts, in the order they are tried.</summary>
    public IReadOnlyList<string> Formats => _formats;

    /// <inheritdoc />
    public DateParseResult Parse(string rawInput)
    {
        var text = Normalize(rawInput);

        if (text.Length == 0)
        {
            return DateParseResult.Invalid(text, "The line is empty.");
        }

        // DateTimeStyles.AllowWhiteSpaces tolerates extra spaces such as "June  2, 2022".
        if (DateOnly.TryParseExact(text, _formats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var date))
        {
            return DateParseResult.Valid(text, date);
        }

        return DateParseResult.Invalid(
            text,
            $"'{text}' is not a valid calendar date or is not in a supported format. " +
            $"Supported formats: {string.Join(", ", _formats)}.");
    }

    /// <summary>Trims whitespace and any leading bullet character.</summary>
    private static string Normalize(string? rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return string.Empty;
        }

        return rawInput.Trim().TrimStart(LeadingBulletCharacters).Trim();
    }
}
