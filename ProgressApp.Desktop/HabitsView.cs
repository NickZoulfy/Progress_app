using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Each row: the last 7 days as dots, a circle to tick today, and the habit
public class HabitsView : DockPanel
{

    private static readonly IBrush Missed = Brush.Parse("#333333");

    private readonly List<Habit> _habits;
    private readonly Action _save;
    private readonly StackPanel _rows = new() { Spacing = 10 };
    private readonly Control _form; // the blank row, kept so typed text stays
    private DateTime _today = DateTime.Today;

    // "done / total" for today, shown in the top right of the tile
    public TextBlock Counter { get; } = Ui.Label("", 14, Ui.Muted, bold: true);

    public HabitsView(List<Habit> habits, Action save)
    {
        (_habits, _save) = (habits, save);

        _form = BuildForm();
        Children.Add(Ui.Scrolling(_rows));
        Refresh();

        // Starts the new day if the app stays open past midnight
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        timer.Tick += (_, _) =>
        {
            if (_today != DateTime.Today) Refresh();
        };
        timer.Start();
    }

    private static string DayKey(DateTime day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private void Changed()
    {
        _save();
        Refresh();
    }

    private void Refresh()
    {
        _today = DateTime.Today;
        _rows.Children.Clear();
        foreach (var habit in _habits)
            _rows.Children.Add(Row(habit));
        _rows.Children.Add(_form);
        Counter.Text = $"{_habits.Count(h => h.Done.Contains(DayKey(_today)))}/{_habits.Count}";
    }

    private Control Row(Habit habit)
    {
        var done = habit.Done.Contains(DayKey(_today));

        // Oldest on the left, today last with a white ring
        var dots = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center
        };
        for (var back = 6; back >= 0; back--)
        {
            var day = _today.AddDays(-back);
            var size = back == 0 ? 13 : 9;
            var dot = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(size / 2.0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = habit.Done.Contains(DayKey(day)) ? Ui.Accent : Missed,
                BorderBrush = Ui.Text,
                BorderThickness = new Thickness(back == 0 ? 2 : 0)
            };
            ToolTip.SetTip(dot, day.ToString("dddd d MMMM", CultureInfo.InvariantCulture));
            dots.Children.Add(dot);
        }

        var check = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(2),
            BorderBrush = done ? Ui.Accent : Ui.Muted,
            Background = done ? Ui.Accent : Brushes.Transparent,
            Margin = new Thickness(12, 0, 10, 0),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = new TextBlock
            {
                Text = done ? "✓" : "",
                FontSize = 12,
                Foreground = Ui.Background,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        check.PointerPressed += (_, _) =>
        {
            var key = DayKey(DateTime.Today);
            if (!habit.Done.Remove(key)) habit.Done.Add(key);
            Changed();
        };

        var delete = Ui.SmallButton("×", () => { _habits.Remove(habit); Changed(); });

        var row = new DockPanel();
        DockPanel.SetDock(dots, Dock.Left);
        DockPanel.SetDock(check, Dock.Left);
        DockPanel.SetDock(delete, Dock.Right);
        row.Children.Add(dots);
        row.Children.Add(check);
        row.Children.Add(delete);
        row.Children.Add(Ui.Label(habit.Name, 14));
        return row;
    }

    // The blank row under the last habit, laid out like the others
    private Control BuildForm()
    {
        var name = Ui.Blank("New habit");

        void Add()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) return;
            _habits.Add(new Habit { Name = name.Text.Trim() });
            name.Text = "";
            Changed();
            // Ready for the next one
            Dispatcher.UIThread.Post(() => { name.Focus(); name.BringIntoView(); });
        }

        Ui.OnEnter(Add, name);

        var dots = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center
        };
        for (var i = 0; i < 7; i++)
        {
            var size = i == 6 ? 13 : 9;
            dots.Children.Add(new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(size / 2.0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = Missed,
                Opacity = 0.5
            });
        }

        var circle = new Border
        {
            Width = 22,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            BorderThickness = new Thickness(2),
            BorderBrush = Ui.Line,
            Margin = new Thickness(12, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        var button = Ui.SmallButton("Add", Add);
        button.Margin = new Thickness(6, 0, 0, 0);

        var row = new DockPanel();
        DockPanel.SetDock(dots, Dock.Left);
        DockPanel.SetDock(circle, Dock.Left);
        DockPanel.SetDock(button, Dock.Right);
        row.Children.Add(dots);
        row.Children.Add(circle);
        row.Children.Add(button);
        row.Children.Add(name);
        return row;
    }
}
