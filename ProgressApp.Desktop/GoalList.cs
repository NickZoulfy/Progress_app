using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Used by both the goal tracker and the gym tile
public class GoalList : DockPanel
{
    private const int Limit = 8; // the window has no scrolling

    private readonly List<Goal> _goals;
    private readonly Action _save;
    private readonly string _unit;
    private readonly double _step;
    private readonly StackPanel _rows = new() { Spacing = 14 };

    public GoalList(List<Goal> goals, Action save, string namePlaceholder, string unit, double step)
    {
        (_goals, _save, _unit, _step) = (goals, save, unit, step);

        var form = BuildForm(namePlaceholder);
        SetDock(form, Dock.Bottom);
        Children.Add(form);
        Children.Add(new Border { ClipToBounds = true, Child = _rows });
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
        if (_goals.Count == 0)
            _rows.Children.Add(Ui.Label("Nothing here yet. Add one below.", color: Ui.Muted));
        foreach (var goal in _goals)
            _rows.Children.Add(Row(goal));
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

    private Control BuildForm(string namePlaceholder)
    {
        var name = new TextBox { PlaceholderText = namePlaceholder };
        var current = new TextBox { PlaceholderText = "Now", MinWidth = 0 };
        var target = new TextBox { PlaceholderText = "Target", MinWidth = 0 };

        var hint = Ui.Label("", 12, Ui.Accent);
        hint.IsVisible = false;

        void Explain(string text, TextBox? box = null)
        {
            hint.Text = text;
            hint.IsVisible = true;
            box?.Focus();
        }

        void Add()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { Explain("Type a name first", name); return; }
            if (_goals.Count >= Limit) { Explain("The list is full, delete one first"); return; }

            // Without a target, a goal is a simple task (0 / 1). Gym goals need one.
            var goalTarget = 1.0;
            var needsTarget = _unit == "kg" || !string.IsNullOrWhiteSpace(target.Text);
            if (needsTarget && (!TryNumber(target.Text, out goalTarget) || goalTarget <= 0))
            {
                Explain("Type a target number above 0", target);
                return;
            }
            TryNumber(current.Text, out var now); // empty means 0

            _goals.Add(new Goal
            {
                Name = name.Text.Trim(),
                Current = Math.Max(0, now),
                Target = goalTarget,
                Unit = _unit,
                Step = _step
            });
            name.Text = current.Text = target.Text = "";
            hint.IsVisible = false;
            Changed();
        }

        var add = Ui.SmallButton("Add", Add);

        var numbers = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,Auto"), ColumnSpacing = 6 };
        Grid.SetColumn(target, 1);
        Grid.SetColumn(add, 2);
        numbers.Children.Add(current);
        numbers.Children.Add(target);
        numbers.Children.Add(add);

        var form = new StackPanel { Spacing = 6, Margin = new Thickness(0, 12, 0, 0) };
        form.Children.Add(name);
        form.Children.Add(numbers);
        form.Children.Add(hint);
        return form;
    }
}
