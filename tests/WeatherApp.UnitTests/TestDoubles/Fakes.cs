using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using WeatherApp.Application.Abstractions;
using WeatherApp.Domain;

namespace WeatherApp.UnitTests.TestDoubles;

/// <summary>Shared sample data for tests.</summary>
internal static class Samples
{
    public static readonly GeoLocation Dallas = new("Dallas, TX", 32.78, -96.8);

    public static WeatherReading Reading(DateOnly date, GeoLocation? location = null, double? min = 5.5, double? max = 18.2, double? rain = 0.4) =>
        new(date, location ?? Dallas, min, max, rain, "°C", "mm", "fake", new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
}

/// <summary>A provider whose answers are scripted per date; counts calls so tests can assert "no HTTP call".</summary>
internal sealed class FakeWeatherProvider : IWeatherProvider
{
    private readonly Func<DateOnly, WeatherResult> _answer;
    private readonly ConcurrentDictionary<DateOnly, int> _calls = new();

    public FakeWeatherProvider(Func<DateOnly, WeatherResult>? answer = null) =>
        _answer = answer ?? (d => WeatherResult.Fetched(Samples.Reading(d)));

    public string Name => "fake";

    public int TotalCalls => _calls.Values.Sum();

    public int CallsFor(DateOnly date) => _calls.GetValueOrDefault(date);

    public Task<WeatherResult> GetDailyWeatherAsync(DateOnly date, GeoLocation location, CancellationToken cancellationToken)
    {
        _calls.AddOrUpdate(date, 1, (_, n) => n + 1);
        return Task.FromResult(_answer(date));
    }
}

/// <summary>In-memory repository; can be told to fail on read or write.</summary>
internal sealed class InMemoryWeatherStore : IWeatherStore
{
    public ConcurrentDictionary<DateOnly, WeatherReading> Items { get; } = new();

    public bool FailOnRead { get; set; }

    public bool FailOnWrite { get; set; }

    public int Saves { get; private set; }

    public Task<WeatherReading?> TryGetAsync(DateOnly date, CancellationToken cancellationToken)
    {
        if (FailOnRead)
        {
            throw new IOException("Simulated read failure");
        }

        return Task.FromResult(Items.TryGetValue(date, out var r) ? r : null);
    }

    public Task SaveAsync(WeatherReading reading, CancellationToken cancellationToken)
    {
        if (FailOnWrite)
        {
            throw new IOException("Simulated write failure");
        }

        Saves++;
        Items[reading.Date] = reading;
        return Task.CompletedTask;
    }
}

/// <summary>Returns the given lines, or throws if told to.</summary>
internal sealed class FakeDateSource : IDateSource
{
    private readonly IReadOnlyList<string> _lines;

    public FakeDateSource(params string[] lines) => _lines = lines;

    public Exception? ThrowOnRead { get; set; }

    public Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken cancellationToken) =>
        ThrowOnRead is null ? Task.FromResult(_lines) : Task.FromException<IReadOnlyList<string>>(ThrowOnRead);
}

/// <summary>Always returns the same provider, without the caching decorator.</summary>
internal sealed class FakeProviderFactory : IWeatherProviderFactory
{
    private readonly IWeatherProvider _provider;

    public FakeProviderFactory(IWeatherProvider provider) => _provider = provider;

    public string? LastKey { get; private set; }

    public IWeatherProvider Create(string providerKey)
    {
        LastKey = providerKey;
        return _provider;
    }
}

/// <summary>A clock frozen at a chosen instant.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>Minimal IHostEnvironment pointing at a folder.</summary>
internal sealed class FakeHostEnvironment : IHostEnvironment
{
    public FakeHostEnvironment(string contentRoot) => ContentRootPath = contentRoot;

    public string EnvironmentName { get; set; } = "Testing";

    public string ApplicationName { get; set; } = "WeatherApp.Tests";

    public string ContentRootPath { get; set; }

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

/// <summary>
/// Scripted HTTP handler: each call takes the next response (or exception) from the queue.
/// Records every request so tests can assert on URLs and call counts.
/// </summary>
internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> _steps = new();

    public List<Uri> Requests { get; } = [];

    public StubHttpHandler Respond(HttpStatusCode status, string body = "", string mediaType = "application/json")
    {
        _steps.Enqueue((_, _) => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType),
        }));
        return this;
    }

    public StubHttpHandler Throw(Exception exception)
    {
        _steps.Enqueue((_, _) => Task.FromException<HttpResponseMessage>(exception));
        return this;
    }

    /// <summary>Never answers until cancelled (simulates a hanging server).</summary>
    public StubHttpHandler Hang()
    {
        _steps.Enqueue(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        });
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        if (_steps.Count == 0)
        {
            throw new InvalidOperationException("StubHttpHandler received more requests than were scripted.");
        }

        return _steps.Dequeue()(request, cancellationToken);
    }
}

/// <summary>Creates and deletes a unique temporary folder.</summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "weatherapp-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup.
        }
    }
}
