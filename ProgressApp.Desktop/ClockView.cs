using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ProgressApp.Desktop;

// Date and greeting top left, month ring top right, day progress at the bottom
public class ClockView : DockPanel
{
    private readonly TextBlock _day = Ui.Label("", 14, Ui.Muted);
    private readonly TextBlock _date = Ui.Label("", 34, bold: true);
    private readonly TextBlock _greeting = Ui.Label("", 14, Ui.Muted);
    private readonly TextBlock _dayPercent = Ui.Label("", 11, Ui.Muted);
    private readonly TextBlock _monthPercent = Ui.Label("", 18, bold: true);
    private readonly TextBlock _month = Ui.Label("", 11, Ui.Muted);
    private readonly Ring _ring = new() { Width = 82, Height = 82 };
    private readonly ProgressBar _dayBar = new()
    {
        Maximum = 100,
        MinWidth = 0,
        Height = 8,
        Foreground = Ui.Accent,
        Background = Ui.Line
    };

    public ClockView()
    {
        // Bottom: caption on the right, bar under it
        _dayPercent.HorizontalAlignment = HorizontalAlignment.Right;
        var bottom = new StackPanel { Spacing = 4 };
        bottom.Children.Add(_dayPercent);
        bottom.Children.Add(_dayBar);
        SetDock(bottom, Dock.Bottom);

        // Top right: the ring with its two lines of text inside
        var inside = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _monthPercent.HorizontalAlignment = _month.HorizontalAlignment = HorizontalAlignment.Center;
        inside.Children.Add(_monthPercent);
        inside.Children.Add(_month);
        var circle = new Grid { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, 0, 0, 0) };
        circle.Children.Add(_ring);
        circle.Children.Add(inside);
        SetDock(circle, Dock.Right);

        // Top left: shrinks if the tile gets narrow
        var text = new StackPanel();
        text.Children.Add(_day);
        text.Children.Add(_date);
        text.Children.Add(_greeting);
        var shrink = new Viewbox
        {
            Child = text,
            StretchDirection = Avalonia.Media.StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };

        Children.Add(bottom);
        Children.Add(circle);
        Children.Add(shrink);

        Tick();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    private void Tick()
    {
        var now = DateTime.Now;
        var english = CultureInfo.InvariantCulture;
        var dayDone = now.TimeOfDay.TotalDays;
        var monthDone = (now.Day - 1 + dayDone) / DateTime.DaysInMonth(now.Year, now.Month);

        _day.Text = now.ToString("dddd", english);
        _date.Text = now.ToString("MMMM d", english);
        _greeting.Text = now.Hour >= 5 && now.Hour < 17 ? "Good morning" : "Good evening";

        _dayBar.Value = dayDone * 100;
        _dayPercent.Text = $"{(int)(dayDone * 100)}% of day completed";

        _monthPercent.Text = $"{(int)(monthDone * 100)}%";
        _month.Text = now.ToString("MMM", english);
        _ring.Show(monthDone);
    }
}

// A hollow circle, filled clockwise from the top
public class Ring : Control
{
    private const double Thickness = 7;
    private double _part; // 0 to 1

    public void Show(double part)
    {
        _part = Math.Clamp(part, 0, 0.9999);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = (Math.Min(Bounds.Width, Bounds.Height) - Thickness) / 2;
        if (radius <= 0) return;

        context.DrawEllipse(null, new Pen(Ui.Line, Thickness), center, radius, radius);
        if (_part <= 0) return;

        var angle = _part * 2 * Math.PI;
        var start = new Point(center.X, center.Y - radius);
        var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));

        var arc = new StreamGeometry();
        using (var path = arc.Open())
        {
            path.BeginFigure(start, false);
            path.ArcTo(end, new Size(radius, radius), 0, _part > 0.5, SweepDirection.Clockwise);
            path.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(Ui.Accent, Thickness, lineCap: PenLineCap.Round), arc);
    }
}
