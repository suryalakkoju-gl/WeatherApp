using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Application.Abstractions;
using WeatherApp.Infrastructure.DateSources;
using WeatherApp.UnitTests.TestDoubles;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WeatherApp.UnitTests.Infrastructure;

public sealed class FileDateSourceTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private FileDateSource Create(string fileName) =>
        new(
            MsOptions.Create(new DateSourceOptions { FilePath = fileName }),
            new FakeHostEnvironment(_temp.Path),
            NullLogger<FileDateSource>.Instance);

    [Fact]
    public async Task Reads_every_line_in_order()
    {
        await File.WriteAllLinesAsync(Path.Combine(_temp.Path, "dates.txt"), new[] { "02/27/2021", "June 2, 2022", "", "April 31, 2022" });

        var lines = await Create("dates.txt").ReadLinesAsync(CancellationToken.None);

        Assert.Equal(new[] { "02/27/2021", "June 2, 2022", "", "April 31, 2022" }, lines);
    }

    [Fact]
    public async Task Missing_file_throws_a_clear_exception()
    {
        var source = Create("does-not-exist.txt");

        var ex = await Assert.ThrowsAsync<DateSourceUnavailableException>(() => source.ReadLinesAsync(CancellationToken.None));
        Assert.Contains("does-not-exist.txt", ex.Message);
    }

    [Fact]
    public void Relative_paths_are_resolved_from_the_content_root()
    {
        File.WriteAllText(Path.Combine(_temp.Path, "dates.txt"), "02/27/2021");

        Assert.Equal(Path.Combine(_temp.Path, "dates.txt"), Create("dates.txt").FilePath);
    }
}
