using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ProgressApp.Desktop;

// Today's hours with - and + on top, the last 7 days below
public class SleepView : DockPanel
{
    private const double Step = 0.5;
    private const double Goal = 7;

    private readonly Dictionary<string, double> _sleep;
    private readonly Action _save;
    private readonly TextBlock _hours = Ui.Label("", 30, bold: true);
    private readonly TextBlock _average = Ui.Label("", 12, Ui.Muted);
    private readonly SleepGraph _graph;
    private DateTime _today = DateTime.Today;

    public SleepView(Dictionary<string, double> sleep, Action save)
    {
        (_sleep, _save) = (sleep, save);
        _graph = new SleepGraph(sleep, Goal);

        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        top.Children.Add(Ui.SmallButton("−", () => Change(-Step)));
        top.Children.Add(Ui.SmallButton("+", () => Change(Step)));
        _hours.Margin = new Thickness(8, 0, 0, 0);
        top.Children.Add(_hours);
        _average.Margin = new Thickness(8, 0, 0, 0);
        top.Children.Add(_average);

        SetDock(top, Dock.Top);
        Children.Add(top);
        Children.Add(_graph);
        Refresh();

        // Moves on to the new day if the app stays open past midnight
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        timer.Tick += (_, _) =>
        {
            if (_today == DateTime.Today) return;
            _today = DateTime.Today;
            Refresh();
        };
        timer.Start();
    }

    public static string Key(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Number(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private void Change(double by)
    {
        _today = DateTime.Today;
        var key = Key(_today);

        // The first press on a new day starts at 7 hours
        var hours = _sleep.TryGetValue(key, out var old) ? Math.Clamp(old + by, 0, 24) : Goal;
        if (hours <= 0) _sleep.Remove(key);
        else _sleep[key] = hours;

        _save();
        Refresh();
    }

    private void Refresh()
    {
        _hours.Text = _sleep.TryGetValue(Key(_today), out var hours) ? $"{Number(hours)} h" : "– h";
        var average = _graph.Average();
        _average.Text = average is null ? "today" : $"today  •  avg {Number(average.Value)} h";
        _graph.InvalidateVisual();
    }
}

// Bars for each day, a solid line at the goal and a dotted line at your average
public class SleepGraph : Control
{
    private readonly Dictionary<string, double> _sleep;
    private readonly double _goal;

    public SleepGraph(Dictionary<string, double> sleep, double goal)
    {
        (_sleep, _goal) = (sleep, goal);
        Margin = new Thickness(0, 12, 0, 0);
        ClipToBounds = true;
    }

    // Oldest first, ending today. Null means nothing was logged.
    private (DateTime Day, double? Hours)[] LastWeek() => Enumerable.Range(0, 7)
        .Select(i => DateTime.Today.AddDays(i - 6))
        .Select(day => (day, _sleep.TryGetValue(SleepView.Key(day), out var h) ? h : (double?)null))
        .ToArray();

    // Only counts the days you logged
    public double? Average() => LastWeek().Average(d => d.Hours);

    public override void Render(DrawingContext context)
    {
        const double labels = 18;  // room for day names under the bars
        const double side = 28;    // room for "7h" on the right
        var width = Bounds.Width - side;
        var height = Bounds.Height - labels - 14;
        if (width <= 0 || height <= 0) return;

        var week = LastWeek();
        var max = Math.Max(10, week.Max(d => d.Hours ?? 0));
        double Y(double hours) => 14 + height - hours / max * height;

        var slot = width / 7;
        var bar = Math.Min(slot * 0.6, 40);
        for (var i = 0; i < week.Length; i++)
        {
            var (day, hours) = week[i];
            var center = slot * i + slot / 2;

            if (hours is double h)
            {
                context.FillRectangle(Ui.Accent, new Rect(center - bar / 2, Y(h), bar, Y(0) - Y(h)), 4);
                // Written at the foot of the bar, so the two lines never cross it
                var inside = Y(0) - Y(h) >= 18;
                Write(context, SleepView.Number(h), center, inside ? Y(0) - 17 : Y(h) - 14,
                    inside ? Ui.Background : Ui.Text);
            }
            Write(context, day.ToString("ddd", CultureInfo.InvariantCulture), center, Y(0) + 3, Ui.Muted);
        }

        context.DrawLine(new Pen(Ui.Line, 1), new Point(0, Y(0)), new Point(width, Y(0)));
        context.DrawLine(new Pen(Ui.Text, 1.5), new Point(0, Y(_goal)), new Point(width, Y(_goal)));
        Write(context, $"{SleepView.Number(_goal)}h", width + side / 2, Y(_goal) - 7, Ui.Text);

        if (Average() is double average)
        {
            var dotted = new Pen(Ui.Muted, 2, new DashStyle(new double[] { 1, 2 }, 0));
            context.DrawLine(dotted, new Point(0, Y(average)), new Point(width, Y(average)));
            // Kept clear of the "7h" label when the two are close
            var shift = Math.Abs(Y(average) - Y(_goal)) < 12 ? (average >= _goal ? -19 : 5) : -7;
            Write(context, "avg", width + side / 2, Y(average) + shift, Ui.Muted);
        }
    }

    private static void Write(DrawingContext context, string text, double centerX, double y, IBrush color)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            Typeface.Default, 11, color);
        context.DrawText(formatted, new Point(centerX - formatted.Width / 2, y));
    }
}
