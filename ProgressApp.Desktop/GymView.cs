using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Saved workouts on the left, a calendar of colored squares at the bottom
public class GymView : DockPanel
{
    private readonly List<Workout> _workouts;
    private readonly Action _save;
    private readonly StackPanel _rows = new() { Spacing = 6 };
    private readonly DayCalendar _calendar;

    // Sits in the top right corner of the tile
    public Button AddButton { get; }

    public GymView(List<Workout> workouts, Action save)
    {
        (_workouts, _save) = (workouts, save);
        _calendar = new DayCalendar(day => workouts
            .Where(w => w.Day == day)
            .Select(w => (Ui.WorkoutColor(w.Type), w.DisplayTitle))
            .ToList());
        AddButton = Ui.SmallButton("Add a workout", () => { });

        var list = Ui.Scrolling(_rows);
        list.Width = 260;
        list.HorizontalAlignment = HorizontalAlignment.Left;

        SetDock(_calendar, Dock.Bottom);
        Children.Add(_calendar);
        Children.Add(list);
        Refresh();

        // Moves the calendar on if the app stays open past midnight
        var day = DateTime.Today;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        timer.Tick += (_, _) =>
        {
            if (day == DateTime.Today) return;
            day = DateTime.Today;
            _calendar.InvalidateVisual();
        };
        timer.Start();
    }

    public void Refresh()
    {
        _rows.Children.Clear();
        if (_workouts.Count == 0)
            _rows.Children.Add(Ui.Label("No workouts yet", color: Ui.Muted));

        // Newest first
        for (var i = _workouts.Count - 1; i >= 0; i--)
            _rows.Children.Add(Row(_workouts[i]));
        _calendar.InvalidateVisual();
    }

    private Control Row(Workout workout)
    {
        var stripe = new Border
        {
            Width = 4,
            CornerRadius = new CornerRadius(2),
            Background = Ui.WorkoutColor(workout.Type),
            Margin = new Thickness(0, 2, 8, 2)
        };

        var date = DateTime.TryParse(workout.Day, CultureInfo.InvariantCulture, out var day)
            ? day.ToString("ddd d MMM", CultureInfo.InvariantCulture)
            : workout.Day;
        var text = new StackPanel();
        text.Children.Add(Ui.Label(workout.DisplayTitle, 13));
        text.Children.Add(Ui.Label($"{workout.Type}  •  {date}", 10, Ui.Muted));

        // Deleting takes two clicks
        var sure = false;
        Button delete = null!;
        delete = Ui.SmallButton("×", () =>
        {
            if (!sure)
            {
                sure = true;
                delete.Content = "Delete?";
                return;
            }
            _workouts.Remove(workout);
            _save();
            Refresh();
        });
        delete.Padding = new Thickness(6, 0);
        delete.LostFocus += (_, _) =>
        {
            sure = false;
            delete.Content = "×";
        };

        var row = new DockPanel();
        SetDock(stripe, Dock.Left);
        SetDock(delete, Dock.Right);
        row.Children.Add(stripe);
        row.Children.Add(delete);
        row.Children.Add(text);
        return row;
    }
}
