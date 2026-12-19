using System.Globalization;
using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Domain;
using WeatherApp.Infrastructure.OpenMeteo;
using WeatherApp.UnitTests.TestDoubles;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WeatherApp.UnitTests.Infrastructure;

public class OpenMeteoWeatherProviderTests
{
    private static readonly DateOnly Date = new(2021, 2, 27);
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly StubHttpHandler _http = new();

    private OpenMeteoWeatherProvider CreateProvider() =>
        new(
            new HttpClient(_http) { BaseAddress = new Uri("https://archive.example.test/") },
            MsOptions.Create(new OpenMeteoOptions()),
            new FixedTimeProvider(Now),
            NullLogger<OpenMeteoWeatherProvider>.Instance);

    private static string Body(string date, string min, string max, string rain) => $$"""
        {
          "latitude": 32.77, "longitude": -96.8, "timezone": "America/Chicago",
          "daily_units": { "time": "iso8601", "temperature_2m_max": "°C", "temperature_2m_min": "°C", "precipitation_sum": "mm" },
          "daily": {
            "time": ["{{date}}"],
            "temperature_2m_max": [{{max}}],
            "temperature_2m_min": [{{min}}],
            "precipitation_sum": [{{rain}}]
          }
        }
        """;

    [Fact]
    public async Task Maps_a_successful_response_to_a_reading()
    {
        _http.Respond(HttpStatusCode.OK, Body("2021-02-27", "-2.5", "10.1", "0.3"));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        var reading = result.Reading!;
        Assert.Equal(-2.5, reading.MinTemperature);
        Assert.Equal(10.1, reading.MaxTemperature);
        Assert.Equal(0.3, reading.Precipitation);
        Assert.Equal("°C", reading.TemperatureUnit);
        Assert.Equal("mm", reading.PrecipitationUnit);
        Assert.Equal("open-meteo", reading.Source);
        Assert.Equal(Date, reading.Date);
        Assert.Null(result.Message);
    }

    [Fact]
    public async Task Sends_the_expected_query_string()
    {
        _http.Respond(HttpStatusCode.OK, Body("2021-02-27", "1", "2", "0"));

        await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        var url = Assert.Single(_http.Requests).ToString();
        Assert.StartsWith("https://archive.example.test/v1/archive?", url);
        Assert.Contains("latitude=32.78", url);
        Assert.Contains("longitude=-96.8", url);
        Assert.Contains("start_date=2021-02-27", url);
        Assert.Contains("end_date=2021-02-27", url);
        Assert.Contains("daily=temperature_2m_max,temperature_2m_min,precipitation_sum", url);
        Assert.Contains("timezone=auto", url);
    }

    [Fact]
    public async Task Query_string_uses_invariant_numbers_on_any_machine_culture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE"); // would format 32.78 as "32,78"
            _http.Respond(HttpStatusCode.OK, Body("2021-02-27", "1", "2", "0"));

            await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

            Assert.Contains("latitude=32.78", _http.Requests[0].ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public async Task All_null_values_mean_no_data()
    {
        _http.Respond(HttpStatusCode.OK, Body("2021-02-27", "null", "null", "null"));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
        Assert.Null(result.Reading);
    }

    [Fact]
    public async Task Some_null_values_return_a_partial_reading_with_a_note()
    {
        _http.Respond(HttpStatusCode.OK, Body("2021-02-27", "4.0", "12.0", "null"));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        Assert.Null(result.Reading!.Precipitation);
        Assert.Equal(WeatherResult.PartialDataMessage, result.Message);
    }

    [Fact]
    public async Task Missing_daily_block_means_no_data()
    {
        _http.Respond(HttpStatusCode.OK, """{ "latitude": 32.77, "longitude": -96.8 }""");

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
    }

    [Fact]
    public async Task Response_for_a_different_date_means_no_data()
    {
        _http.Respond(HttpStatusCode.OK, Body("2021-02-28", "1", "2", "0"));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
    }

    [Fact]
    public async Task Bad_request_with_a_reason_is_reported_as_no_data()
    {
        _http.Respond(HttpStatusCode.BadRequest, """{ "error": true, "reason": "Parameter 'start_date' is out of allowed range" }""");

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
        Assert.Contains("out of allowed range", result.Message);
    }

    [Fact]
    public async Task Server_error_is_reported_as_api_error()
    {
        _http.Respond(HttpStatusCode.InternalServerError, "<html>oops</html>", "text/html");

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.ApiError, result.Status);
        Assert.Contains("500", result.Message);
    }

    [Fact]
    public async Task Network_failure_is_reported_as_api_error()
    {
        _http.Throw(new HttpRequestException("No such host is known."));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.ApiError, result.Status);
        Assert.Contains("could not be reached", result.Message);
    }

    [Fact]
    public async Task Timeout_is_reported_as_api_error()
    {
        _http.Throw(new TimeoutException("The request timed out."));

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.ApiError, result.Status);
    }

    [Fact]
    public async Task Malformed_json_is_reported_as_api_error()
    {
        _http.Respond(HttpStatusCode.OK, "{ this is not json");

        var result = await CreateProvider().GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.ApiError, result.Status);
    }

    [Fact]
    public async Task Future_date_is_answered_locally_without_an_http_call()
    {
        var result = await CreateProvider().GetDailyWeatherAsync(new DateOnly(2027, 1, 1), Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
        Assert.Contains("future", result.Message);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Date_before_the_archive_starts_is_answered_locally()
    {
        var result = await CreateProvider().GetDailyWeatherAsync(new DateOnly(1930, 1, 1), Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
        Assert.Empty(_http.Requests);
    }
}
