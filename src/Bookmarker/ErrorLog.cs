// Where errors go now that the app has no console window. Console output is still written (it is
// visible under `dotnet run`), and is also appended to FilePath once that is set.
//
// Send error lines here. Never write bookmark content, URLs from the user's files or secrets: the
// file is plain text in the user's profile.
public static class ErrorLog
{
    private static readonly Lock Gate = new();

    public static string DefaultPath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bookmarker", "errors.log");

    // Null means console only: the in-memory test server and unit tests never write a file.
    public static string? FilePath { get; set; }

    // Above this size the file is moved to errors.log.old before the next line is written.
    internal static long MaxBytes { get; set; } = 1024 * 1024;

    public static void Write(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}";
        Console.WriteLine(line);

        if (FilePath is not { Length: > 0 } path) return;

        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                {
                    File.Move(path, path + ".old", overwrite: true);
                }
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Logging must never break a request.
            }
        }
    }
}
