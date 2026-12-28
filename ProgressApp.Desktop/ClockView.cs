using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ProgressApp.Desktop;

// Grows and shrinks with its tile
public class ClockView : Viewbox
{
    private readonly TextBlock _time = Ui.Label("", 64, bold: true);
    private readonly TextBlock _date = Ui.Label("", 16, Ui.Muted);

    public ClockView()
    {
        _time.HorizontalAlignment = _date.HorizontalAlignment = HorizontalAlignment.Center;
        Stretch = Stretch.Uniform;

        var panel = new StackPanel();
        panel.Children.Add(_time);
        panel.Children.Add(_date);
        Child = panel;

        Tick();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    private void Tick()
    {
        var now = DateTime.Now;
        _time.Text = now.ToString("HH:mm", CultureInfo.InvariantCulture);
        _date.Text = now.ToString("dddd, d MMMM", CultureInfo.InvariantCulture);
    }
}
