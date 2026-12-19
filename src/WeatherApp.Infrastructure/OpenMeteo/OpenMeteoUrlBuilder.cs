using System.Globalization;
using System.Text;
using WeatherApp.Domain;

namespace WeatherApp.Infrastructure.OpenMeteo;

/// <summary>
/// Builder: creates the relative archive URL, for example
/// <c>v1/archive?latitude=32.78&amp;longitude=-96.8&amp;start_date=2021-02-27&amp;end_date=2021-02-27&amp;daily=...&amp;timezone=auto</c>.
/// <para>
/// Numbers are formatted with <see cref="CultureInfo.InvariantCulture"/>. Without it, a server running
/// with a German or French culture would send "32,78" and Open-Meteo would reject the request.
/// </para>
/// </summary>
internal static class OpenMeteoUrlBuilder
{
    /// <summary>Builds the URL for one day at one location.</summary>
    public static string BuildDailyUrl(OpenMeteoOptions options, GeoLocation location, DateOnly date)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var query = new StringBuilder()
            .Append("latitude=").Append(location.Latitude.ToString(CultureInfo.InvariantCulture))
            .Append("&longitude=").Append(location.Longitude.ToString(CultureInfo.InvariantCulture))
            .Append("&start_date=").Append(day)
            .Append("&end_date=").Append(day)
            .Append("&daily=").Append(string.Join(',', OpenMeteoVariables.All))
            .Append("&timezone=").Append(Uri.EscapeDataString(options.Timezone))
            .Append("&temperature_unit=").Append(Uri.EscapeDataString(options.TemperatureUnit))
            .Append("&precipitation_unit=").Append(Uri.EscapeDataString(options.PrecipitationUnit));

        return $"{options.ArchivePath.TrimStart('/')}?{query}";
    }
}
