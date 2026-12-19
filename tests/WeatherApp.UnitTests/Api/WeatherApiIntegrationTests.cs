using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using WeatherApp.Application.Abstractions;
using WeatherApp.Domain;
using WeatherApp.UnitTests.TestDoubles;

namespace WeatherApp.UnitTests.Api;

/// <summary>
/// Hosts the real API in memory (real DI, middleware, endpoint, JSON settings and error handling)
/// and swaps only the edges: dates come from a fake source and weather from a fake provider,
/// so the test is fast and never calls the internet.
/// </summary>
public sealed class WeatherApiIntegrationTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private WebApplicationFactory<Program> CreateFactory(IDateSource dateSource) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Storage:FolderPath", Path.Combine(_temp.Path, "weather-data"));
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(dateSource);
                services.AddSingleton<IWeatherProviderFactory>(new FakeProviderFactory(new FakeWeatherProvider()));
            });
        });

    [Theory]
    [InlineData("/api/v1/weather")]
    [InlineData("/api/weather")]
    public async Task Returns_one_item_per_date_with_iso_dates_and_status(string route)
    {
        using var factory = CreateFactory(new FakeDateSource("02/27/2021", "June 2, 2022", "Jul-13-2020", "April 31, 2022"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;

        Assert.Equal("Dallas, TX", root.GetProperty("location").GetProperty("name").GetString());
        Assert.Equal(4, root.GetProperty("summary").GetProperty("total").GetInt32());
        Assert.Equal(3, root.GetProperty("summary").GetProperty("succeeded").GetInt32());

        var items = root.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(4, items.Count);
        Assert.Equal("2021-02-27", items[0].GetProperty("date").GetString());
        Assert.Equal("success", items[0].GetProperty("status").GetString());
        Assert.Equal(5.5, items[0].GetProperty("minTemperature").GetDouble());
        Assert.Equal(JsonValueKind.Null, items[3].GetProperty("date").ValueKind);
        Assert.Equal("invalidDate", items[3].GetProperty("status").GetString());
        Assert.Equal("April 31, 2022", items[3].GetProperty("rawInput").GetString());
    }

    [Fact]
    public async Task Missing_input_file_returns_problem_details()
    {
        var source = new FakeDateSource { ThrowOnRead = new DateSourceUnavailableException("The input file was not found: dates.txt") };
        using var factory = CreateFactory(source);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/weather");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("The input dates could not be read.", json.RootElement.GetProperty("title").GetString());
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        using var factory = CreateFactory(new FakeDateSource());
        using var client = factory.CreateClient();

        var body = await client.GetStringAsync("/health");

        Assert.Equal("Healthy", body);
    }

    [Fact]
    public void Enum_values_are_documented_in_the_contract()
    {
        // Guards the camelCase status names the Angular UI depends on.
        var names = Enum.GetNames<WeatherStatus>().Select(n => JsonNamingPolicy.CamelCase.ConvertName(n));
        Assert.Equal(new[] { "success", "cached", "invalidDate", "noData", "apiError" }, names);
    }
}
