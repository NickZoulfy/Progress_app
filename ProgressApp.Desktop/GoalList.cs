using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Goal rows, with a blank row at the end to add the next one
public class GoalList : DockPanel
{
    private readonly List<Goal> _goals;
    private readonly Action _save;
    private readonly StackPanel _rows = new() { Spacing = 14 };
    private readonly Control _form; // kept so typed text stays

    public GoalList(List<Goal> goals, Action save)
    {
        (_goals, _save) = (goals, save);

        _form = BuildForm();
        Children.Add(Ui.Scrolling(_rows));
        Refresh();
    }

    private static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // Accepts both 2.5 and 2,5
    private static bool TryNumber(string? text, out double value) =>
        double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value);

    private void Changed()
    {
        _save();
        Refresh();
    }

    private void Refresh()
    {
        _rows.Children.Clear();
        foreach (var goal in _goals)
            _rows.Children.Add(Row(goal));
        _rows.Children.Add(_form);
    }

    private Control Row(Goal goal)
    {
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        buttons.Children.Add(Ui.SmallButton("−", () => { goal.Change(-1); Changed(); }));
        buttons.Children.Add(Ui.SmallButton("+", () => { goal.Change(1); Changed(); }));
        buttons.Children.Add(Ui.SmallButton("×", () => { _goals.Remove(goal); Changed(); }));
        DockPanel.SetDock(buttons, Dock.Right);

        var text = new StackPanel();
        text.Children.Add(Ui.Label(goal.Name, 14));
        var amount = $"{Number(goal.Current)} / {Number(goal.Target)} {goal.Unit}".TrimEnd();
        text.Children.Add(Ui.Label($"{amount}  •  {Math.Floor(goal.Progress * 100)}%", 12, Ui.Muted));

        var top = new DockPanel();
        top.Children.Add(buttons);
        top.Children.Add(text);

        var row = new StackPanel { Spacing = 6 };
        row.Children.Add(top);
        row.Children.Add(new ProgressBar
        {
            Maximum = 100,
            Value = goal.Progress * 100,
            MinWidth = 0,
            Height = 6,
            Foreground = Ui.Accent,
            Background = Ui.Line
        });
        return row;
    }

    private Control BuildForm()
    {
        var name = Ui.Blank("New goal");
        var current = Ui.Blank("Now");
        var target = Ui.Blank("Target");

        var hint = Ui.Label("", 12, Ui.Accent);
        hint.IsVisible = false;

        void Explain(string text, TextBox box)
        {
            hint.Text = text;
            hint.IsVisible = true;
            box.Focus();
        }

        void Add()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { Explain("Type a name first", name); return; }

            // Without a target, a goal is a simple task (0 / 1)
            var goalTarget = 1.0;
            if (!string.IsNullOrWhiteSpace(target.Text) && (!TryNumber(target.Text, out goalTarget) || goalTarget <= 0))
            {
                Explain("Type a target number above 0", target);
                return;
            }
            TryNumber(current.Text, out var now); // empty means 0

            _goals.Add(new Goal { Name = name.Text.Trim(), Current = Math.Max(0, now), Target = goalTarget });
            name.Text = current.Text = target.Text = "";
            hint.IsVisible = false;
            Changed();
            // Ready for the next one
            // (the whole add row is scrolled into view)
            Dispatcher.UIThread.Post(() => { name.Focus(); _form.BringIntoView(); }, DispatcherPriority.Background);
        }

        Ui.OnEnter(Add, name, current, target);

        var numbers = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,Auto"), ColumnSpacing = 6 };
        var add = Ui.SmallButton("Add", Add);
        Grid.SetColumn(target, 1);
        Grid.SetColumn(add, 2);
        numbers.Children.Add(current);
        numbers.Children.Add(target);
        numbers.Children.Add(add);

        var form = new StackPanel { Spacing = 6 };
        form.Children.Add(name);
        form.Children.Add(numbers);
        form.Children.Add(hint);
        return form;
    }
}
