namespace WeatherApp.Infrastructure;

/// <summary>
/// Resolves relative paths from configuration in a predictable way, so the app finds
/// dates.txt and weather-data whether it is started from Visual Studio, <c>dotnet run</c>,
/// <c>dotnet test</c> or a published folder.
/// </summary>
internal static class PathResolver
{
    /// <summary>
    /// Returns <paramref name="configuredPath"/> unchanged if it is absolute; otherwise combines it
    /// with <paramref name="contentRoot"/>.
    /// </summary>
    public static string Resolve(string configuredPath, string contentRoot) =>
        Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(Path.Combine(contentRoot, configuredPath));

    /// <summary>
    /// For an input file: try the content root first (the project folder during development),
    /// then the application's base directory (next to the .dll, where the build copies the file).
    /// Returns the first path that exists, or the content-root path if neither exists.
    /// </summary>
    public static string ResolveExistingFile(string configuredPath, string contentRoot)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return configuredPath;
        }

        var fromContentRoot = Resolve(configuredPath, contentRoot);
        if (File.Exists(fromContentRoot))
        {
            return fromContentRoot;
        }

        var fromBaseDirectory = Resolve(configuredPath, AppContext.BaseDirectory);
        return File.Exists(fromBaseDirectory) ? fromBaseDirectory : fromContentRoot;
    }
}
