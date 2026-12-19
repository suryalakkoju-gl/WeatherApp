using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WeatherApp.Infrastructure.Http;

/// <summary>Settings bound from the "HttpResilience" section of appsettings.json.</summary>
public sealed class HttpResilienceOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "HttpResilience";

    /// <summary>Timeout for a single attempt.</summary>
    public int AttemptTimeoutSeconds { get; set; } = 10;

    /// <summary>How many times a failed attempt is retried (0 = no retries).</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>First retry delay; each further retry doubles it (exponential backoff).</summary>
    public int BaseDelayMilliseconds { get; set; } = 300;

    /// <summary>Longest wait honoured from a Retry-After header.</summary>
    public int MaxRetryAfterSeconds { get; set; } = 5;
}

/// <summary>
/// A small resilience handler in the outgoing HTTP pipeline: per-attempt timeout plus retries with
/// exponential backoff and jitter for transient failures (network errors, timeouts, 408, 429, 5xx).
/// <para>
/// In a production service this would usually be <c>Microsoft.Extensions.Http.Resilience</c> (Polly).
/// It is hand-written here so the solution builds with no NuGet packages, and because it is a
/// good example of a <see cref="DelegatingHandler"/> — the same pattern as ASP.NET Core middleware,
/// but for outgoing calls.
/// </para>
/// <para>Non-transient errors (for example 400 Bad Request) are returned immediately and never retried.</para>
/// </summary>
public sealed class RetryHandler : DelegatingHandler
{
    private readonly HttpResilienceOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RetryHandler> _logger;

    /// <summary>Creates the handler.</summary>
    public RetryHandler(IOptions<HttpResilienceOptions> options, TimeProvider timeProvider, ILogger<RetryHandler> logger)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var attemptTimeout = TimeSpan.FromSeconds(Math.Max(1, _options.AttemptTimeoutSeconds));
        var maxRetries = Math.Max(0, _options.MaxRetries);

        for (var attempt = 0; ; attempt++)
        {
            var isLastAttempt = attempt >= maxRetries;

            // Linked token: cancelled either by the caller or by this attempt's timeout.
            using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCts.CancelAfter(attemptTimeout);

            TimeSpan? retryAfter = null;
            try
            {
                var response = await base.SendAsync(request, attemptCts.Token);

                if (!IsTransient(response.StatusCode) || isLastAttempt)
                {
                    return response;
                }

                retryAfter = response.Headers.RetryAfter?.Delta;
                _logger.LogWarning(
                    "Transient HTTP {StatusCode} from {Uri} (attempt {Attempt}); retrying",
                    (int)response.StatusCode, request.RequestUri, attempt + 1);
                response.Dispose();
            }
            catch (HttpRequestException ex) when (!isLastAttempt)
            {
                _logger.LogWarning(ex, "Network error calling {Uri} (attempt {Attempt}); retrying", request.RequestUri, attempt + 1);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Our own timeout fired, not the caller's cancellation.
                if (isLastAttempt)
                {
                    throw new TimeoutException(
                        $"The request to {request.RequestUri?.Host} timed out after {maxRetries + 1} attempt(s) of {attemptTimeout.TotalSeconds:0}s.");
                }

                _logger.LogWarning("Timeout calling {Uri} (attempt {Attempt}); retrying", request.RequestUri, attempt + 1);
            }

            await Task.Delay(GetDelay(attempt, retryAfter), _timeProvider, cancellationToken);
        }
    }

    /// <summary>Status codes worth retrying: the server may succeed if asked again shortly.</summary>
    internal static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    /// <summary>Exponential backoff (base, 2x, 4x...) plus up to 50% random jitter, or the server's Retry-After.</summary>
    private TimeSpan GetDelay(int attempt, TimeSpan? retryAfter)
    {
        if (retryAfter is { } serverDelay && serverDelay > TimeSpan.Zero)
        {
            return TimeSpan.FromSeconds(Math.Min(serverDelay.TotalSeconds, _options.MaxRetryAfterSeconds));
        }

        var baseMs = Math.Max(0, _options.BaseDelayMilliseconds);
        if (baseMs == 0)
        {
            return TimeSpan.Zero;
        }

        var exponential = baseMs * Math.Pow(2, attempt);
        var jitter = Random.Shared.NextDouble() * baseMs * 0.5;
        return TimeSpan.FromMilliseconds(exponential + jitter);
    }
}
