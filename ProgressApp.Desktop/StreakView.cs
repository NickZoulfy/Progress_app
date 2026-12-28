using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Each row: Complete button, current streak, then the habit with its milestone bar
public class StreakView : DockPanel
{

    private readonly List<Habit> _habits;
    private readonly Action _save;
    private readonly StackPanel _rows = new() { Spacing = 12 };
    private readonly Control _form; // the blank row, kept so typed text stays
    private DateTime _today = DateTime.Today;

    public StreakView(List<Habit> habits, Action save)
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
    }

    private Control Row(Habit habit)
    {
        var done = habit.IsDone(_today);
        var streak = habit.Streak(_today);
        var next = Habit.NextMilestone(streak);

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
        if (done) complete.Foreground = Ui.Accent;

        var number = Ui.Label(streak.ToString(), 30, done ? Ui.Accent : Ui.Text, bold: true);
        number.MinWidth = 40;
        number.TextAlignment = TextAlignment.Center;
        number.Margin = new Thickness(4, 0, 6, 0);

        var delete = Ui.SmallButton("×", () => { _habits.Remove(habit); Changed(); });
        delete.VerticalAlignment = VerticalAlignment.Center;
        delete.Margin = new Thickness(8, 0, 0, 0);

        // Name, bar and text are stacked so long names have room
        var middle = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        middle.Children.Add(Ui.Label(habit.Name, 13));
        middle.Children.Add(new ProgressBar
        {
            Maximum = next,
            Value = streak,
            MinWidth = 0,
            Height = 6,
            Foreground = Ui.Accent,
            Background = Ui.Line
        });
        middle.Children.Add(Ui.Label($"{next - streak} to go for {next}", 11, Ui.Muted));

        var row = new DockPanel();
        DockPanel.SetDock(complete, Dock.Left);
        DockPanel.SetDock(number, Dock.Left);
        DockPanel.SetDock(delete, Dock.Right);
        row.Children.Add(complete);
        row.Children.Add(number);
        row.Children.Add(delete);
        row.Children.Add(middle);
        return row;
    }

    // The blank row under the last streak, laid out like the others
    private Control BuildForm()
    {
        var name = Ui.Blank("New daily habit");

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

        var button = Ui.SmallButton("Add", Add);
        button.Width = 80;
        button.FontSize = 12;
        button.Padding = new Thickness(4, 6);
        button.VerticalAlignment = VerticalAlignment.Center;

        var number = Ui.Label("0", 30, Ui.Line, bold: true);
        number.MinWidth = 40;
        number.TextAlignment = TextAlignment.Center;
        number.Margin = new Thickness(4, 0, 6, 0);

        var row = new DockPanel();
        DockPanel.SetDock(button, Dock.Left);
        DockPanel.SetDock(number, Dock.Left);
        row.Children.Add(button);
        row.Children.Add(number);
        row.Children.Add(name);
        return row;
    }
}
