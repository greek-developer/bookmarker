using System.Diagnostics;

// The app's only visible surface: a notification-area icon with "Open UI" and "Exit". Windows Forms
// needs an STA thread with a message loop, so the icon runs on its own thread beside Kestrel.
public static class TrayIcon
{
    // The page a click opens. Null when the server has no address (the in-memory test server), so
    // that no icon is shown then. Assumes the app always listens on loopback.
    public static string? HomePageUrl(IEnumerable<string>? addresses)
    {
        if (addresses?.FirstOrDefault() is not { } first) return null;
        var address = BindingAddress.Parse(first);
        return $"{address.Scheme}://localhost:{address.Port}/";
    }

    public static void Start(string url, Action exit, CancellationToken stopping)
    {
        var thread = new Thread(() => Run(url, exit, stopping)) { IsBackground = true, Name = "tray-icon" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public static ContextMenuStrip CreateMenu(Action open, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open UI", null, (_, _) => open());
        menu.Items.Add("Exit", null, (_, _) => exit());
        return menu;
    }

    // The one icon, embedded in the assembly: the tray shows it and GET /favicon.ico serves it.
    public static Stream OpenIconFile() =>
        typeof(TrayIcon).Assembly.GetManifestResourceStream("bookmarker.ico")!;

    public static Icon LoadIcon(Size size)
    {
        using var stream = OpenIconFile();
        return new Icon(stream, size);
    }

    private static void Run(string url, Action exit, CancellationToken stopping)
    {
        // Without this the process is DPI-unaware and Windows stretches a 16 px icon on a scaled display.
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        void Open()
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                // No default browser. This runs on the tray thread, where an unhandled exception ends the app.
                ErrorLog.Write($"ERROR: could not open {url}: {ex.Message}");
            }
        }

        using var menu = CreateMenu(Open, exit);
        using var image = LoadIcon(SystemInformation.SmallIconSize);
        using var icon = new NotifyIcon
        {
            Icon = image,
            Text = $"Bookmarker ({url})",
            ContextMenuStrip = menu,
            Visible = true,
        };
        icon.DoubleClick += (_, _) => Open();

        // Create the handle now, so that a stop from another thread can be marshalled to this one.
        _ = menu.Handle;
        using var registration = stopping.Register(() => menu.BeginInvoke(Application.ExitThread));
        Application.Run();
    }
}
