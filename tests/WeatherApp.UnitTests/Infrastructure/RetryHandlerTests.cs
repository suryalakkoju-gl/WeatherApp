using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherApp.Infrastructure.Http;
using WeatherApp.UnitTests.TestDoubles;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace WeatherApp.UnitTests.Infrastructure;

public class RetryHandlerTests
{
    private readonly StubHttpHandler _inner = new();

    private HttpClient CreateClient(int maxRetries = 3, int attemptTimeoutSeconds = 5)
    {
        var options = new HttpResilienceOptions
        {
            MaxRetries = maxRetries,
            AttemptTimeoutSeconds = attemptTimeoutSeconds,
            BaseDelayMilliseconds = 0, // no waiting in unit tests
        };

        var handler = new RetryHandler(MsOptions.Create(options), TimeProvider.System, NullLogger<RetryHandler>.Instance)
        {
            InnerHandler = _inner,
        };

        return new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") };
    }

    [Fact]
    public async Task Retries_a_transient_server_error_and_returns_the_success()
    {
        _inner.Respond(HttpStatusCode.ServiceUnavailable).Respond(HttpStatusCode.OK, "{}");

        using var response = await CreateClient().GetAsync("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, _inner.Requests.Count);
    }

    [Fact]
    public async Task Retries_a_network_error()
    {
        _inner.Throw(new HttpRequestException("connection reset")).Respond(HttpStatusCode.OK, "{}");

        using var response = await CreateClient().GetAsync("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, _inner.Requests.Count);
    }

    [Fact]
    public async Task Does_not_retry_a_client_error()
    {
        _inner.Respond(HttpStatusCode.BadRequest);

        using var response = await CreateClient().GetAsync("data");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single(_inner.Requests);
    }

    [Fact]
    public async Task Gives_up_after_max_retries_and_returns_the_last_response()
    {
        _inner.Respond(HttpStatusCode.ServiceUnavailable)
              .Respond(HttpStatusCode.ServiceUnavailable)
              .Respond(HttpStatusCode.BadGateway);

        using var response = await CreateClient(maxRetries: 2).GetAsync("data");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal(3, _inner.Requests.Count);
    }

    [Fact]
    public async Task Network_error_on_the_last_attempt_is_rethrown()
    {
        _inner.Throw(new HttpRequestException("down")).Throw(new HttpRequestException("still down"));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateClient(maxRetries: 1).GetAsync("data"));
        Assert.Equal(2, _inner.Requests.Count);
    }

    [Fact]
    public async Task A_hanging_attempt_times_out_and_is_retried()
    {
        _inner.Hang().Respond(HttpStatusCode.OK, "{}");

        using var response = await CreateClient(maxRetries: 1, attemptTimeoutSeconds: 1).GetAsync("data");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, _inner.Requests.Count);
    }

    [Fact]
    public async Task Timeout_on_the_last_attempt_becomes_a_TimeoutException()
    {
        _inner.Hang();

        await Assert.ThrowsAsync<TimeoutException>(() => CreateClient(maxRetries: 0, attemptTimeoutSeconds: 1).GetAsync("data"));
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout, true)]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.InternalServerError, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.BadRequest, false)]
    [InlineData(HttpStatusCode.NotFound, false)]
    [InlineData(HttpStatusCode.OK, false)]
    public void Classifies_transient_status_codes(HttpStatusCode status, bool expected)
    {
        Assert.Equal(expected, RetryHandler.IsTransient(status));
    }
}
