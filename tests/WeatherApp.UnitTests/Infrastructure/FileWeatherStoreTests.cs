using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Infrastructure.Storage;
using WeatherApp.UnitTests.TestDoubles;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WeatherApp.UnitTests.Infrastructure;

public sealed class FileWeatherStoreTests : IDisposable
{
    private static readonly DateOnly Date = new(2021, 2, 27);

    private readonly TempFolder _temp = new();
    private readonly FileWeatherStore _store;

    public FileWeatherStoreTests()
    {
        _store = new FileWeatherStore(
            MsOptions.Create(new StorageOptions { FolderPath = "weather-data" }),
            new FakeHostEnvironment(_temp.Path),
            NullLogger<FileWeatherStore>.Instance);
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task Returns_null_when_nothing_is_stored()
    {
        Assert.Null(await _store.TryGetAsync(Date, CancellationToken.None));
    }

    [Fact]
    public async Task Saves_and_reads_back_the_same_reading()
    {
        var reading = Samples.Reading(Date);

        await _store.SaveAsync(reading, CancellationToken.None);
        var loaded = await _store.TryGetAsync(Date, CancellationToken.None);

        Assert.Equal(reading, loaded);
    }

    [Fact]
    public async Task Writes_one_file_per_date_named_yyyy_MM_dd_json()
    {
        await _store.SaveAsync(Samples.Reading(Date), CancellationToken.None);

        var expected = Path.Combine(_temp.Path, "weather-data", "2021-02-27.json");
        Assert.True(File.Exists(expected));
        Assert.Equal(expected, _store.GetFilePath(Date));
    }

    [Fact]
    public async Task Leaves_no_temporary_files_behind()
    {
        await _store.SaveAsync(Samples.Reading(Date), CancellationToken.None);

        var files = Directory.GetFiles(Path.Combine(_temp.Path, "weather-data"));
        Assert.Single(files);
    }

    [Fact]
    public async Task Overwrites_an_existing_file()
    {
        await _store.SaveAsync(Samples.Reading(Date, min: 1), CancellationToken.None);
        await _store.SaveAsync(Samples.Reading(Date, min: 2), CancellationToken.None);

        var loaded = await _store.TryGetAsync(Date, CancellationToken.None);
        Assert.Equal(2, loaded!.MinTemperature);
    }

    [Fact]
    public async Task Ignores_a_file_whose_content_is_for_another_date()
    {
        await _store.SaveAsync(Samples.Reading(new DateOnly(2020, 1, 1)), CancellationToken.None);
        File.Copy(_store.GetFilePath(new DateOnly(2020, 1, 1)), _store.GetFilePath(Date));

        Assert.Null(await _store.TryGetAsync(Date, CancellationToken.None));
    }

    [Fact]
    public async Task Concurrent_saves_for_the_same_date_do_not_fail()
    {
        var saves = Enumerable.Range(0, 20)
            .Select(i => _store.SaveAsync(Samples.Reading(Date, min: i), CancellationToken.None));

        await Task.WhenAll(saves);

        Assert.NotNull(await _store.TryGetAsync(Date, CancellationToken.None));
        Assert.Single(Directory.GetFiles(Path.Combine(_temp.Path, "weather-data")));
    }
}
