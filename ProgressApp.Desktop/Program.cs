using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace ProgressApp.Desktop;

public static class Program
{
    [STAThread]
    public static void Main(string[] args) =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            // The window class Hyprland sees
            .With(new X11PlatformOptions { WmClass = "progress-app" })
            .StartWithClassicDesktopLifetime(args);
}

public class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;

        // Text boxes stay dark, also while typing
        Resources["TextControlBackground"] = Ui.Field;
        Resources["TextControlBackgroundPointerOver"] = Ui.Field;
        Resources["TextControlBackgroundFocused"] = Ui.Field;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
