using System.Globalization;
using WeatherApp.Application.Options;
using WeatherApp.Application.Parsing;

namespace WeatherApp.UnitTests.Application;

public class DateParserTests
{
    private static DateParser CreateParser(params string[] formats) =>
        new(Microsoft.Extensions.Options.Options.Create(new DateParsingOptions { AcceptedFormats = [.. formats] }));

    [Theory]
    [InlineData("02/27/2021", "2021-02-27")]
    [InlineData("June 2, 2022", "2022-06-02")]
    [InlineData("Jul-13-2020", "2020-07-13")]
    public void Parses_every_valid_format_from_the_exercise_into_iso(string input, string expectedIso)
    {
        var result = CreateParser().Parse(input);

        Assert.True(result.IsValid, result.Error);
        Assert.Equal(expectedIso, result.Date!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Assert.Null(result.Error);
    }

    [Theory]
    [InlineData("April 31, 2022")]   // the exercise's invalid date: April has 30 days
    [InlineData("02/29/2021")]       // 2021 is not a leap year
    [InlineData("13/01/2021")]       // month 13
    [InlineData("not a date")]
    [InlineData("2021/02/27")]       // unsupported format
    public void Rejects_impossible_or_unsupported_dates_without_throwing(string input)
    {
        var result = CreateParser().Parse(input);

        Assert.False(result.IsValid);
        Assert.Null(result.Date);
        Assert.Contains(input, result.Error);
        Assert.Equal(input, result.RawInput);
    }

    [Fact]
    public void Accepts_leap_day_in_a_leap_year()
    {
        var result = CreateParser().Parse("February 29, 2024");

        Assert.Equal(new DateOnly(2024, 2, 29), result.Date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_input_is_invalid(string input)
    {
        var result = CreateParser().Parse(input);

        Assert.False(result.IsValid);
        Assert.Equal("The line is empty.", result.Error);
    }

    [Theory]
    [InlineData("  02/27/2021  ")]
    [InlineData("• 02/27/2021")]
    [InlineData("* 02/27/2021")]
    public void Trims_whitespace_and_leading_bullets(string input)
    {
        var result = CreateParser().Parse(input);

        Assert.Equal(new DateOnly(2021, 2, 27), result.Date);
        Assert.Equal("02/27/2021", result.RawInput);
    }

    [Fact]
    public void Uses_default_formats_when_none_are_configured()
    {
        var parser = CreateParser();

        Assert.Equal(DateParsingOptions.DefaultFormats.Count, parser.Formats.Count);
    }

    [Fact]
    public void Configured_formats_replace_the_defaults()
    {
        var parser = CreateParser("dd.MM.yyyy");

        Assert.Equal(new DateOnly(2021, 2, 27), parser.Parse("27.02.2021").Date);
        Assert.False(parser.Parse("02/27/2021").IsValid);
    }

    [Fact]
    public void Parsing_does_not_depend_on_the_machine_culture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            // A German machine would read "June" and "02/27" differently with DateTime.Parse.
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var parser = CreateParser();

            Assert.Equal(new DateOnly(2022, 6, 2), parser.Parse("June 2, 2022").Date);
            Assert.Equal(new DateOnly(2021, 2, 27), parser.Parse("02/27/2021").Date);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
