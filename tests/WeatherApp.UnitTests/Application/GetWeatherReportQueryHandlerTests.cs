using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Application.Abstractions;
using WeatherApp.Application.Options;
using WeatherApp.Application.Parsing;
using WeatherApp.Application.Queries;
using WeatherApp.Domain;
using WeatherApp.UnitTests.TestDoubles;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WeatherApp.UnitTests.Application;

public class GetWeatherReportQueryHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private static GetWeatherReportQueryHandler CreateHandler(IDateSource source, IWeatherProvider provider, FakeProviderFactory? factory = null)
    {
        var options = new WeatherOptions
        {
            Provider = "test-provider",
            MaxDegreeOfParallelism = 4,
            Location = new LocationOptions { Name = "Dallas, TX", Latitude = 32.78, Longitude = -96.8 },
        };

        return new GetWeatherReportQueryHandler(
            source,
            new DateParser(MsOptions.Create(new DateParsingOptions())),
            factory ?? new FakeProviderFactory(provider),
            new FixedTimeProvider(Now),
            MsOptions.Create(options),
            NullLogger<GetWeatherReportQueryHandler>.Instance);
    }

    [Fact]
    public async Task Returns_one_entry_per_line_in_file_order_including_invalid_dates()
    {
        var source = new FakeDateSource("02/27/2021", "June 2, 2022", "Jul-13-2020", "April 31, 2022");
        var handler = CreateHandler(source, new FakeWeatherProvider());

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        Assert.Equal(4, report.Entries.Count);
        Assert.Equal(
            new DateOnly?[] { new DateOnly(2021, 2, 27), new DateOnly(2022, 6, 2), new DateOnly(2020, 7, 13), null },
            report.Entries.Select(e => e.Date).ToArray());
        Assert.Equal(WeatherStatus.InvalidDate, report.Entries[3].Status);
        Assert.Equal("April 31, 2022", report.Entries[3].RawInput);
        Assert.Equal(3, report.SuccessCount);
        Assert.Equal(1, report.ProblemCount);
    }

    [Fact]
    public async Task Invalid_dates_never_reach_the_provider()
    {
        var provider = new FakeWeatherProvider();
        var handler = CreateHandler(new FakeDateSource("April 31, 2022", "nonsense"), provider);

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        Assert.Equal(0, provider.TotalCalls);
        Assert.All(report.Entries, e => Assert.Equal(WeatherStatus.InvalidDate, e.Status));
    }

    [Fact]
    public async Task Blank_lines_and_comments_are_ignored()
    {
        var handler = CreateHandler(new FakeDateSource("# header", "", "   ", "02/27/2021"), new FakeWeatherProvider());

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        var entry = Assert.Single(report.Entries);
        Assert.Equal(new DateOnly(2021, 2, 27), entry.Date);
    }

    [Fact]
    public async Task The_same_date_written_twice_is_fetched_once()
    {
        var provider = new FakeWeatherProvider();
        var handler = CreateHandler(new FakeDateSource("02/27/2021", "2021-02-27"), provider);

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        Assert.Equal(2, report.Entries.Count);
        Assert.Equal(1, provider.CallsFor(new DateOnly(2021, 2, 27)));
    }

    [Fact]
    public async Task A_provider_exception_only_fails_that_date()
    {
        var bad = new DateOnly(2022, 6, 2);
        var provider = new FakeWeatherProvider(d => d == bad
            ? throw new InvalidOperationException("unexpected")
            : WeatherResult.Fetched(Samples.Reading(d)));
        var handler = CreateHandler(new FakeDateSource("02/27/2021", "June 2, 2022"), provider);

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        Assert.Equal(WeatherStatus.Success, report.Entries[0].Status);
        Assert.Equal(WeatherStatus.ApiError, report.Entries[1].Status);
        Assert.NotNull(report.Entries[1].Message);
    }

    [Fact]
    public async Task Provider_results_are_copied_into_the_entries()
    {
        var provider = new FakeWeatherProvider(d => WeatherResult.NoData("not yet"));
        var handler = CreateHandler(new FakeDateSource("02/27/2021"), provider);

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        var entry = Assert.Single(report.Entries);
        Assert.Equal(WeatherStatus.NoData, entry.Status);
        Assert.Equal("not yet", entry.Message);
        Assert.Null(entry.MinTemperature);
    }

    [Fact]
    public async Task Uses_the_configured_provider_key_location_and_clock()
    {
        var factory = new FakeProviderFactory(new FakeWeatherProvider());
        var handler = CreateHandler(new FakeDateSource("02/27/2021"), new FakeWeatherProvider(), factory);

        var report = await handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None);

        Assert.Equal("test-provider", factory.LastKey);
        Assert.Equal(Samples.Dallas, report.Location);
        Assert.Equal(Now, report.GeneratedAtUtc);
    }

    [Fact]
    public async Task An_unreadable_date_source_fails_the_whole_request()
    {
        var source = new FakeDateSource { ThrowOnRead = new DateSourceUnavailableException("missing") };
        var handler = CreateHandler(source, new FakeWeatherProvider());

        await Assert.ThrowsAsync<DateSourceUnavailableException>(
            () => handler.HandleAsync(new GetWeatherReportQuery(), CancellationToken.None));
    }
}
