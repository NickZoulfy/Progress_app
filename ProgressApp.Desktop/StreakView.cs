using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Streak rows with their own colors, and a calendar at the bottom
public class StreakView : DockPanel
{
    private readonly List<Habit> _habits;
    private readonly Action _save;
    private readonly StackPanel _rows = new() { Spacing = 12 };
    private readonly DayCalendar _calendar;
    private DateTime _today = DateTime.Today;

    // Sits in the top right corner of the tile
    public Button AddButton { get; }

    public StreakView(List<Habit> habits, Action save)
    {
        (_habits, _save) = (habits, save);

        // Streaks made before colors existed get one each
        for (var i = 0; i < habits.Count; i++)
            if (habits[i].Color == "") habits[i].Color = NextColor(i);

        _calendar = new DayCalendar(day => habits
            .Where(h => h.Done.Contains(day))
            .Select(h => (ColorChoice.Brushed(h.Color), h.Name))
            .ToList());

        AddButton = Ui.SmallButton("Add a streak", () => { });
        AddButton.Flyout = AddForm();

        SetDock(_calendar, Dock.Bottom);
        Children.Add(_calendar);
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

    private static string NextColor(int count) => ColorChoice.Palette[count % ColorChoice.Palette.Length];

    private void Changed()
    {
        _save();
        Refresh();
    }

    private void Refresh()
    {
        _today = DateTime.Today;
        _rows.Children.Clear();
        if (_habits.Count == 0)
            _rows.Children.Add(Ui.Label("No streaks yet", color: Ui.Muted));
        foreach (var habit in _habits)
            _rows.Children.Add(Row(habit));
        _calendar.InvalidateVisual();
    }

    // The small window under "Add a streak": name and color
    private Flyout AddForm()
    {
        var name = Ui.Blank("New daily habit");
        name.Width = 160;
        var colors = new ColorChoice(NextColor(_habits.Count));
        var flyout = new Flyout();

        void Add()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { name.Focus(); return; }
            _habits.Add(new Habit { Name = name.Text.Trim(), Color = colors.Selected });
            name.Text = "";
            flyout.Hide();
            Changed();
        }

        Ui.OnEnter(Add, name);

        var add = Ui.SmallButton("Add", Add);
        add.HorizontalAlignment = HorizontalAlignment.Right;

        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(name);
        form.Children.Add(colors);
        form.Children.Add(add);
        flyout.Content = form;
        flyout.Opened += (_, _) => name.Focus();
        return flyout;
    }

    // The colored dot; click it to change the color
    private Button ColorDot(Habit habit)
    {
        var flyout = new Flyout();
        flyout.Content = new ColorChoice(habit.Color, hex =>
        {
            habit.Color = hex;
            flyout.Hide();
            Changed();
        });

        var dot = new Button
        {
            Content = new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(6),
                Background = ColorChoice.Brushed(habit.Color)
            },
            Background = Brushes.Transparent,
            Padding = new Thickness(3),
            VerticalAlignment = VerticalAlignment.Center,
            Flyout = flyout
        };
        ToolTip.SetTip(dot, "Change color");
        return dot;
    }

    private Control Row(Habit habit)
    {
        var done = habit.IsDone(_today);
        var streak = habit.Streak(_today);
        var next = Habit.NextMilestone(streak);
        var color = ColorChoice.Brushed(habit.Color);

        // Pressing it again undoes a mistake
        var complete = Ui.SmallButton(done ? "Done ✓" : "Complete", () =>
        {
            var key = Habit.DayKey(DateTime.Today);
            if (!habit.Done.Remove(key)) habit.Done.Add(key);
            Changed();
        });
        complete.Width = 80;
        complete.FontSize = 12;
        complete.Padding = new Thickness(4, 6);
        complete.VerticalAlignment = VerticalAlignment.Center;
        if (done) complete.Foreground = color;

        var number = Ui.Label(streak.ToString(), 30, done ? color : Ui.Text, bold: true);
        number.MinWidth = 40;
        number.TextAlignment = TextAlignment.Center;
        number.Margin = new Thickness(4, 0, 6, 0);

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
            _habits.Remove(habit);
            Changed();
        });
        delete.Padding = new Thickness(6, 0);
        delete.VerticalAlignment = VerticalAlignment.Center;
        delete.LostFocus += (_, _) =>
        {
            sure = false;
            delete.Content = "×";
        };

        var dot = ColorDot(habit);
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        title.Children.Add(dot);
        title.Children.Add(Ui.Label(habit.Name, 13));

        var middle = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        middle.Children.Add(title);
        middle.Children.Add(new ProgressBar
        {
            Maximum = next,
            Value = streak,
            MinWidth = 0,
            Height = 6,
            Foreground = color,
            Background = Ui.Line
        });
        middle.Children.Add(Ui.Label($"{next - streak} to go for {next}", 11, Ui.Muted));

        var row = new DockPanel();
        SetDock(complete, Dock.Left);
        SetDock(number, Dock.Left);
        SetDock(delete, Dock.Right);
        row.Children.Add(complete);
        row.Children.Add(number);
        row.Children.Add(delete);
        row.Children.Add(middle);
        return row;
    }
}
