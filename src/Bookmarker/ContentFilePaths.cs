// Resolves the entries of a tab's Files list. Covered by specs/configuration.md, "Relative paths".
internal static class ContentFilePaths
{
    // An absolute entry is returned exactly as written. Anything else is anchored to the folder of
    // the root config file that was loaded — never the working directory, which for a Windows
    // Service is whatever the service manager hands out. A blank entry resolves to nothing.
    public static string? Resolve(string configured, string configFilePath)
    {
        if (string.IsNullOrWhiteSpace(configured)) return null;
        if (Path.IsPathRooted(configured)) return configured;

        // Backslash is a separator on Windows only; fold both to the platform's, so an entry
        // written on one machine still names the same file on another.
        var normalized = configured
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);

        var configFullPath = Path.GetFullPath(configFilePath);
        var configDirectory = Path.GetDirectoryName(configFullPath) ?? configFullPath;

        return Path.GetFullPath(normalized, configDirectory);
    }

    // The entries that resolve to a file that exists, in configured order. Missing files are
    // skipped without comment, relative or not — the spec treats that as a feature.
    public static IEnumerable<string> ResolveExisting(IEnumerable<string> configured, string configFilePath)
    {
        foreach (var entry in configured)
        {
            string? resolved;
            try
            {
                resolved = Resolve(entry, configFilePath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                continue; // a path the OS cannot even form is just another file that is not there
            }

            if (resolved is not null && File.Exists(resolved)) yield return resolved;
        }
    }
}
