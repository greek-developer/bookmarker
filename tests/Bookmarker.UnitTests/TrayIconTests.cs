namespace Bookmarker.UnitTests;

// Covers specs/tray-icon.md - the notification-area icon.
public class TrayIconTests
{
    [Theory]
    [InlineData("http://localhost:5069", "http://localhost:5069/")]
    [InlineData("http://*:5069", "http://localhost:5069/")]
    [InlineData("http://[::]:5069", "http://localhost:5069/")]
    [InlineData("http://0.0.0.0:5069", "http://localhost:5069/")]
    [InlineData("http://192.168.1.20:8080", "http://localhost:8080/")]
    [InlineData("https://localhost:7144", "https://localhost:7144/")]
    public void HomePageUrl_Address_PointsAtLoopbackOnTheSamePort(string address, string expected)
    {
        Assert.Equal(expected, TrayIcon.HomePageUrl([address]));
    }

    [Fact]
    public void HomePageUrl_SeveralAddresses_UsesTheFirst()
    {
        Assert.Equal("https://localhost:7144/", TrayIcon.HomePageUrl(["https://localhost:7144", "http://localhost:5069"]));
    }

    [Fact]
    public void HomePageUrl_NoAddress_IsNull()
    {
        Assert.Null(TrayIcon.HomePageUrl([]));
        Assert.Null(TrayIcon.HomePageUrl(null));
    }

    [Fact]
    public void CreateMenu_HasOpenUiAndExit()
    {
        using var menu = TrayIcon.CreateMenu(() => { }, () => { });

        Assert.Equal(["Open UI", "Exit"], menu.Items.Cast<ToolStripItem>().Select(item => item.Text));
    }

    [Fact]
    public void CreateMenu_ItemsCallTheirActions()
    {
        var calls = new List<string>();
        using var menu = TrayIcon.CreateMenu(() => calls.Add("open"), () => calls.Add("exit"));

        ((ToolStripMenuItem)menu.Items[0]).PerformClick();
        ((ToolStripMenuItem)menu.Items[1]).PerformClick();

        Assert.Equal(["open", "exit"], calls);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(32)]
    [InlineData(48)]
    public void LoadIcon_EmbeddedResource_LoadsAtTheRequestedSize(int size)
    {
        using var icon = TrayIcon.LoadIcon(new Size(size, size));

        Assert.Equal(size, icon.Width);
        Assert.Equal(size, icon.Height);
    }

    [Fact]
    public void OpenIconFile_IsAnIcoFile()
    {
        using var stream = TrayIcon.OpenIconFile();
        var header = new byte[4];
        stream.ReadExactly(header);

        // ICONDIR: reserved 0, type 1 (icon).
        Assert.Equal(new byte[] { 0, 0, 1, 0 }, header);
    }
}
