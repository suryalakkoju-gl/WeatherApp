namespace WeatherApp.Application.Abstractions;

/// <summary>
/// Port: where the raw input dates come from.
/// Today it is dates.txt (see <c>FileDateSource</c> in Infrastructure); it could be a database,
/// a queue or a request body without changing the query handler.
/// </summary>
public interface IDateSource
{
    /// <summary>Returns every raw line from the source, unparsed and in original order.</summary>
    /// <exception cref="DateSourceUnavailableException">The source itself cannot be read (for example the file is missing).</exception>
    Task<IReadOnlyList<string>> ReadLinesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Thrown when the whole date source is unavailable. Unlike a single bad date (which is
/// reported per row), this means there is nothing to process, so the API returns an error.
/// </summary>
public sealed class DateSourceUnavailableException : Exception
{
    /// <summary>Creates the exception.</summary>
    public DateSourceUnavailableException()
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public DateSourceUnavailableException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and the underlying cause.</summary>
    public DateSourceUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
