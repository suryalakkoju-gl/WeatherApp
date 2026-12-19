namespace WeatherApp.Domain;

/// <summary>
/// One row of the final report: one per line of dates.txt, valid or not.
/// This is what the query handler returns and what the API serializes for the UI.
/// </summary>
/// <param name="RawInput">The original text from dates.txt.</param>
/// <param name="Date">The normalized date (serialized as ISO yyyy-MM-dd), or null when the input was invalid.</param>
/// <param name="MinTemperature">Daily minimum temperature, if available.</param>
/// <param name="MaxTemperature">Daily maximum temperature, if available.</param>
/// <param name="Precipitation">Daily precipitation sum, if available.</param>
/// <param name="TemperatureUnit">Unit of the temperatures, if available.</param>
/// <param name="PrecipitationUnit">Unit of the precipitation, if available.</param>
/// <param name="Status">What happened for this line.</param>
/// <param name="Message">Error or informational detail for this line, if any.</param>
public sealed record WeatherEntry(
    string RawInput,
    DateOnly? Date,
    double? MinTemperature,
    double? MaxTemperature,
    double? Precipitation,
    string? TemperatureUnit,
    string? PrecipitationUnit,
    WeatherStatus Status,
    string? Message)
{
    /// <summary>Builds the row for a line that could not be parsed.</summary>
    public static WeatherEntry ForInvalidDate(DateParseResult parsed) =>
        new(parsed.RawInput, null, null, null, null, null, null, WeatherStatus.InvalidDate, parsed.Error);

    /// <summary>Builds the row for a valid date from the provider's result.</summary>
    public static WeatherEntry FromResult(string rawInput, DateOnly date, WeatherResult result) =>
        new(
            rawInput,
            date,
            result.Reading?.MinTemperature,
            result.Reading?.MaxTemperature,
            result.Reading?.Precipitation,
            result.Reading?.TemperatureUnit,
            result.Reading?.PrecipitationUnit,
            result.Status,
            result.Message);
}
