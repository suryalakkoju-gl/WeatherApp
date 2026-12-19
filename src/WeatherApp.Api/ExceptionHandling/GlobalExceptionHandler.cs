using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WeatherApp.Application.Abstractions;

namespace WeatherApp.Api.ExceptionHandling;

/// <summary>
/// Turns unhandled exceptions into RFC 7807 ProblemDetails JSON, so clients (the Angular UI) always get
/// the same error shape: <c>{ "title", "status", "detail", "traceId" }</c>.
/// <para>
/// Only failures of the whole request reach this class. Per-date problems are handled inside the
/// use case and returned as items with a status.
/// </para>
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    /// <summary>Creates the handler.</summary>
    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        IHostEnvironment environment,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        // The client went away; there is nobody to send a response to.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request was cancelled by the client");
            return true;
        }

        var (status, title, detail) = exception switch
        {
            DateSourceUnavailableException ex =>
                (StatusCodes.Status500InternalServerError, "The input dates could not be read.", ex.Message),
            _ =>
                (StatusCodes.Status500InternalServerError, "An unexpected error occurred.",
                    // Never leak internals outside Development.
                    _environment.IsDevelopment() ? exception.Message : "Please try again later."),
        };

        _logger.LogError(exception, "Request failed: {Title}", title);

        httpContext.Response.StatusCode = status;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
            },
        });
    }
}
