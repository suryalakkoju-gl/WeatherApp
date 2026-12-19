using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Application.Caching;
using WeatherApp.Domain;
using WeatherApp.UnitTests.TestDoubles;

namespace WeatherApp.UnitTests.Application;

public class CachedWeatherProviderTests
{
    private static readonly DateOnly Date = new(2021, 2, 27);

    private readonly InMemoryWeatherStore _store = new();

    private CachedWeatherProvider Create(FakeWeatherProvider inner) =>
        new(inner, _store, NullLogger<CachedWeatherProvider>.Instance);

    [Fact]
    public async Task Cache_miss_calls_the_provider_and_saves_the_result()
    {
        var inner = new FakeWeatherProvider();

        var result = await Create(inner).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        Assert.Equal(1, inner.CallsFor(Date));
        Assert.True(_store.Items.ContainsKey(Date));
    }

    [Fact]
    public async Task Cache_hit_returns_cached_values_without_calling_the_provider()
    {
        _store.Items[Date] = Samples.Reading(Date, min: 1.5);
        var inner = new FakeWeatherProvider();

        var result = await Create(inner).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Cached, result.Status);
        Assert.Equal(1.5, result.Reading!.MinTemperature);
        Assert.Equal(0, inner.TotalCalls);
    }

    [Fact]
    public async Task Second_call_for_the_same_date_is_served_from_cache()
    {
        var inner = new FakeWeatherProvider();
        var provider = Create(inner);

        await provider.GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);
        var second = await provider.GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Cached, second.Status);
        Assert.Equal(1, inner.CallsFor(Date));
    }

    [Fact]
    public async Task No_data_results_are_not_cached()
    {
        var inner = new FakeWeatherProvider(_ => WeatherResult.NoData("nothing yet"));

        var result = await Create(inner).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.NoData, result.Status);
        Assert.Equal(0, _store.Saves);
    }

    [Fact]
    public async Task Errors_are_not_cached_so_they_are_retried_next_time()
    {
        var inner = new FakeWeatherProvider(_ => WeatherResult.Failed("boom"));
        var provider = Create(inner);

        await provider.GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);
        await provider.GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(0, _store.Saves);
        Assert.Equal(2, inner.CallsFor(Date));
    }

    [Fact]
    public async Task Cached_reading_for_another_location_is_refetched()
    {
        _store.Items[Date] = Samples.Reading(Date, new GeoLocation("Austin, TX", 30.27, -97.74));
        var inner = new FakeWeatherProvider();

        var result = await Create(inner).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        Assert.Equal(1, inner.CallsFor(Date));
        Assert.Equal(Samples.Dallas, _store.Items[Date].Location);
    }

    [Fact]
    public async Task Unreadable_cache_is_treated_as_a_miss()
    {
        _store.FailOnRead = true;
        var inner = new FakeWeatherProvider();

        var result = await Create(inner).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        Assert.Equal(1, inner.CallsFor(Date));
    }

    [Fact]
    public async Task Failed_cache_write_still_returns_the_values_with_a_note()
    {
        _store.FailOnWrite = true;

        var result = await Create(new FakeWeatherProvider()).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, result.Status);
        Assert.NotNull(result.Reading);
        Assert.Contains("could not be saved", result.Message);
    }

    [Fact]
    public async Task Partial_cached_reading_carries_a_note()
    {
        _store.Items[Date] = Samples.Reading(Date, rain: null);

        var result = await Create(new FakeWeatherProvider()).GetDailyWeatherAsync(Date, Samples.Dallas, CancellationToken.None);

        Assert.Equal(WeatherStatus.Cached, result.Status);
        Assert.Equal(WeatherResult.PartialDataMessage, result.Message);
    }
}
