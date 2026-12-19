using WeatherApp.Domain;

namespace WeatherApp.Application.Abstractions;

/// <summary>
/// Turns one raw text line into a validated calendar date.
/// Implementations must never throw for bad input; they return <see cref="DateParseResult.Invalid"/>.
/// </summary>
public interface IDateParser
{
    /// <summary>Parses one line, for example "02/27/2021", "June 2, 2022" or "Jul-13-2020".</summary>
    DateParseResult Parse(string rawInput);
}
