using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace PortPatrol;

/// <summary>Light or dark. Follows Windows until the user picks the other one; that choice is remembered.</summary>
public static class Theme
{
    static readonly string FilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PortPatrol", "theme.txt");
    static bool? _choice;   // null: follow Windows
    public static bool IsDark { get; private set; }
    public static event Action? Changed;

    public static void Start()
    {
        try { if (File.Exists(FilePath)) _choice = File.ReadAllText(FilePath).Trim() switch { "Dark" => true, "Light" => false, _ => null }; } catch { }
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && _choice == null) Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
        Apply();
    }

    public static void Toggle()
    {
        bool dark = !IsDark;
        _choice = dark == WindowsIsDark() ? null : dark;
        try
        {
            if (_choice == null) File.Delete(FilePath);
            else { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!); File.WriteAllText(FilePath, dark ? "Dark" : "Light"); }
        }
        catch { /* the choice then lasts until the app closes */ }
        Apply();
    }

    static void Apply()
    {
        bool dark = _choice ?? WindowsIsDark();
        IsDark = dark;
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{(dark ? "Dark" : "Light")}.xaml") };
        foreach (Window w in Application.Current.Windows) TitleBar(w);
        Changed?.Invoke();
    }

    /// <summary>Gives a window the theme's text color and title bar. The background is a theme color by name.</summary>
    public static void Dress(Window w, string background)
    {
        w.SetResourceReference(Window.BackgroundProperty, background);
        w.SetResourceReference(Window.ForegroundProperty, "Text");
        w.SourceInitialized += (_, _) => TitleBar(w);
    }

    static void TitleBar(Window w)
    {
        var handle = new WindowInteropHelper(w).Handle;
        int on = IsDark ? 1 : 0;
        if (handle != 0) try { DwmSetWindowAttribute(handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref on, sizeof(int)); } catch { }
    }

    static bool WindowsIsDark()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return k?.GetValue("AppsUseLightTheme") is 0;
        }
        catch { return false; }
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
