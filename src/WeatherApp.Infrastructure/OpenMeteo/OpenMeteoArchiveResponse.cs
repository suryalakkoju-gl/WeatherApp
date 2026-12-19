using System.Text.Json.Serialization;

namespace WeatherApp.Infrastructure.OpenMeteo;

/// <summary>
/// Data transfer objects that mirror Open-Meteo's JSON exactly.
/// They stay inside Infrastructure: the adapter maps them to the domain's <c>WeatherReading</c>,
/// so a change in Open-Meteo's format only affects this folder.
/// Every property is nullable because the exercise asks us to handle empty or missing data.
/// </summary>
internal sealed class OpenMeteoArchiveResponse
{
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }

    [JsonPropertyName("daily_units")]
    public OpenMeteoDailyUnits? DailyUnits { get; set; }

    [JsonPropertyName("daily")]
    public OpenMeteoDaily? Daily { get; set; }
}

/// <summary>Units for each daily variable, for example "°C" and "mm".</summary>
internal sealed class OpenMeteoDailyUnits
{
    [JsonPropertyName(OpenMeteoVariables.TemperatureMax)]
    public string? TemperatureMax { get; set; }

    [JsonPropertyName(OpenMeteoVariables.TemperatureMin)]
    public string? TemperatureMin { get; set; }

    [JsonPropertyName(OpenMeteoVariables.PrecipitationSum)]
    public string? PrecipitationSum { get; set; }
}

/// <summary>
/// Parallel arrays: <c>Time[i]</c> is the date for <c>TemperatureMax[i]</c>, <c>TemperatureMin[i]</c>, and so on.
/// Values can be null when the archive has no measurement yet.
/// </summary>
internal sealed class OpenMeteoDaily
{
    [JsonPropertyName("time")]
    public List<string>? Time { get; set; }

    [JsonPropertyName(OpenMeteoVariables.TemperatureMax)]
    public List<double?>? TemperatureMax { get; set; }

    [JsonPropertyName(OpenMeteoVariables.TemperatureMin)]
    public List<double?>? TemperatureMin { get; set; }

    [JsonPropertyName(OpenMeteoVariables.PrecipitationSum)]
    public List<double?>? PrecipitationSum { get; set; }
}

/// <summary>Shape of Open-Meteo's error body, for example <c>{"error":true,"reason":"..."}</c>.</summary>
internal sealed class OpenMeteoErrorResponse
{
    [JsonPropertyName("error")]
    public bool Error { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

/// <summary>Names of the daily variables we request. One place to change them.</summary>
internal static class OpenMeteoVariables
{
    public const string TemperatureMax = "temperature_2m_max";
    public const string TemperatureMin = "temperature_2m_min";
    public const string PrecipitationSum = "precipitation_sum";

    public static readonly string[] All = [TemperatureMax, TemperatureMin, PrecipitationSum];
}
