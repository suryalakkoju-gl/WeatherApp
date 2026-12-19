namespace WeatherApp.Domain;

/// <summary>
/// Result pattern for parsing one line of dates.txt.
/// Either <see cref="Date"/> is set (valid), or <see cref="Error"/> explains why the line was rejected.
/// </summary>
public sealed record DateParseResult
{
    private DateParseResult(string rawInput, DateOnly? date, string? error)
    {
        RawInput = rawInput;
        Date = date;
        Error = error;
    }

    /// <summary>The original text from dates.txt (trimmed), kept so the UI can show what was rejected.</summary>
    public string RawInput { get; }

    /// <summary>The parsed date, or null when the input was invalid.</summary>
    public DateOnly? Date { get; }

    /// <summary>Why parsing failed, or null when it succeeded.</summary>
    public string? Error { get; }

    /// <summary>True when <see cref="Date"/> holds a real calendar date.</summary>
    public bool IsValid => Date is not null;

    /// <summary>Creates a successful result.</summary>
    public static DateParseResult Valid(string rawInput, DateOnly date) => new(rawInput, date, null);

    /// <summary>Creates a failed result with an explanation.</summary>
    public static DateParseResult Invalid(string rawInput, string error) => new(rawInput, null, error);
}
