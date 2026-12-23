namespace Bookmarker.UnitTests;

// Covers specs/tray-icon.md - where errors go without a console window.
// ErrorLog is static, so these tests share state: the tests of this class run one after another.
public class ErrorLogTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), $"bookmarker-tests-{Guid.NewGuid():N}");

    private readonly long _maxBytes = ErrorLog.MaxBytes;

    private string LogPath => Path.Combine(_directory, "nested", "errors.log");

    public void Dispose()
    {
        ErrorLog.FilePath = null;
        ErrorLog.MaxBytes = _maxBytes;
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void DefaultPath_IsErrorsLogUnderLocalAppData()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(localAppData, "Bookmarker", "errors.log"), ErrorLog.DefaultPath);
    }

    [Fact]
    public void Write_NoFilePath_WritesNoFile()
    {
        ErrorLog.FilePath = null;

        ErrorLog.Write("ERROR: nothing to see");

        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void Write_FilePath_CreatesTheFolderAndAppendsTimestampedLines()
    {
        ErrorLog.FilePath = LogPath;

        ErrorLog.Write("ERROR: first");
        ErrorLog.Write("FATAL: second");

        var lines = File.ReadAllLines(LogPath);
        Assert.Equal(2, lines.Length);
        Assert.Matches(@"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d ERROR: first$", lines[0]);
        Assert.EndsWith("FATAL: second", lines[1]);
    }

    [Fact]
    public void Write_FileOverTheLimit_MovesItToOldFirst()
    {
        ErrorLog.FilePath = LogPath;
        ErrorLog.MaxBytes = 10;
        ErrorLog.Write("ERROR: this line is longer than the limit");

        ErrorLog.Write("ERROR: after the move");

        Assert.Contains("after the move", File.ReadAllText(LogPath));
        Assert.DoesNotContain("longer than the limit", File.ReadAllText(LogPath));
        Assert.Contains("longer than the limit", File.ReadAllText(LogPath + ".old"));
    }

    [Fact]
    public void Write_UnwritablePath_DoesNotThrow()
    {
        Directory.CreateDirectory(_directory);
        // A folder where the file should be: appending to it fails with UnauthorizedAccessException.
        Directory.CreateDirectory(Path.Combine(_directory, "errors.log"));
        ErrorLog.FilePath = Path.Combine(_directory, "errors.log");

        var exception = Record.Exception(() => ErrorLog.Write("ERROR: cannot be stored"));

        Assert.Null(exception);
    }
}
