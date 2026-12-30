using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

public class WorkoutForm : DockPanel
{
    private const int MaxSets = 12;

    private readonly string _type;
    private readonly Action<Workout> _done;
    private readonly TextBlock _hint = Ui.Label("", 12, Ui.Accent);
    private readonly List<Func<Lift?>> _lifts = new(); // reads each exercise block
    private bool _wrong;

    public WorkoutForm(string type, Action back, Action<Workout> done)
    {
        (_type, _done) = (type, done);

        var title = Ui.Label(type, 18, bold: true);
        title.Margin = new Thickness(12, 0, 0, 0);
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
        header.Children.Add(Ui.SmallButton("←", back));
        header.Children.Add(title);
        SetDock(header, Dock.Top);

        var fields = new StackPanel { Spacing = 10 };
        var finish = type == "Exercise" ? Exercise(fields) : Strength(fields);

        var add = Ui.SmallButton("Add workout", finish);
        add.Background = Ui.Accent;
        add.Foreground = Ui.Background;
        add.Padding = new Thickness(18, 8);
        add.HorizontalAlignment = HorizontalAlignment.Right;

        var bottom = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        SetDock(add, Dock.Right);
        bottom.Children.Add(add);
        bottom.Children.Add(_hint);
        SetDock(bottom, Dock.Bottom);

        Children.Add(header);
        Children.Add(bottom);
        Children.Add(Ui.Scrolling(fields));
    }

    private static bool TryNumber(string? text, out double value) =>
        double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && double.IsFinite(value);

    private static string Today => Habit.DayKey(DateTime.Today);

    // Name, duration and an optional tag
    private Action Exercise(StackPanel fields)
    {
        var name = Ui.Blank("Exercise name");
        var minutes = Ui.Blank("Duration in minutes");
        var tag = Ui.Blank("Tag (optional), e.g. biking, climbing");
        fields.Children.Add(name);
        fields.Children.Add(minutes);
        fields.Children.Add(tag);

        void Finish()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { _hint.Text = "Type the exercise name"; return; }
            if (!TryNumber(minutes.Text, out var time) || time <= 0) { _hint.Text = "Type the duration in minutes"; return; }
            _done(new Workout
            {
                Type = _type,
                Day = Today,
                Name = name.Text.Trim(),
                Minutes = time,
                Tag = tag.Text?.Trim() ?? ""
            });
        }

        Ui.OnEnter(Finish, name, minutes, tag);
        return Finish;
    }

    // Any number of exercises, each with weight, sets and reps per set
    private Action Strength(StackPanel fields)
    {
        var title = Ui.Blank("Workout title (optional), e.g. Push day");
        var blocks = new StackPanel { Spacing = 10 };
        var another = Ui.SmallButton("+ Another exercise", () => AddBlock(blocks));
        fields.Children.Add(title);
        fields.Children.Add(blocks);
        fields.Children.Add(another);
        AddBlock(blocks);

        return () =>
        {
            _wrong = false;
            var lifts = _lifts.Select(read => read()).OfType<Lift>().ToList();
            if (_wrong) return;
            if (lifts.Count == 0) { _hint.Text = "Type an exercise name"; return; }
            _done(new Workout { Type = _type, Day = Today, Title = title.Text?.Trim() ?? "", Lifts = lifts });
        };
    }

    private void AddBlock(StackPanel blocks)
    {
        var name = Ui.Blank("Exercise name");
        var weight = Ui.Blank("Weight kg (optional)");
        var reps = new List<TextBox>();
        var boxes = new WrapPanel();
        var count = Ui.Label("", 13, bold: true);
        count.MinWidth = 56;
        count.TextAlignment = Avalonia.Media.TextAlignment.Center;

        void SetCount(int sets)
        {
            sets = Math.Clamp(sets, 1, MaxSets);
            while (reps.Count < sets)
            {
                var box = Ui.Blank($"Set {reps.Count + 1}");
                box.Width = 76;
                box.Margin = new Thickness(0, 0, 6, 6);
                reps.Add(box);
                boxes.Children.Add(box);
            }
            while (reps.Count > sets)
            {
                boxes.Children.Remove(reps[^1]);
                reps.RemoveAt(reps.Count - 1);
            }
            count.Text = sets == 1 ? "1 set" : $"{sets} sets";
        }
        SetCount(3);

        var sets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(8, 0, 0, 0) };
        sets.Children.Add(Ui.SmallButton("−", () => SetCount(reps.Count - 1)));
        sets.Children.Add(count);
        sets.Children.Add(Ui.SmallButton("+", () => SetCount(reps.Count + 1)));

        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,150,Auto"), ColumnSpacing = 6 };
        Grid.SetColumn(weight, 1);
        Grid.SetColumn(sets, 2);
        top.Children.Add(name);
        top.Children.Add(weight);
        top.Children.Add(sets);

        var block = new StackPanel { Spacing = 8 };
        block.Children.Add(top);
        block.Children.Add(Ui.Label("Reps in each set", 11, Ui.Muted));
        block.Children.Add(boxes);
        blocks.Children.Add(new Border
        {
            BorderBrush = Ui.Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 10, 10, 4),
            Child = block
        });

        _lifts.Add(() =>
        {
            var empty = string.IsNullOrWhiteSpace(name.Text) && string.IsNullOrWhiteSpace(weight.Text)
                        && reps.All(r => string.IsNullOrWhiteSpace(r.Text));
            if (empty) return null; // an unused block

            Lift? Fail(string why)
            {
                _hint.Text = why;
                _wrong = true;
                return null;
            }

            if (string.IsNullOrWhiteSpace(name.Text)) return Fail("Every exercise needs a name");

            double? kg = null;
            if (!string.IsNullOrWhiteSpace(weight.Text))
            {
                if (!TryNumber(weight.Text, out var value) || value < 0) return Fail("Weight must be a number");
                kg = value;
            }

            var numbers = new List<int>();
            foreach (var box in reps)
            {
                if (!int.TryParse(box.Text, out var n) || n <= 0) return Fail("Fill in the reps for every set");
                numbers.Add(n);
            }
            return new Lift { Name = name.Text.Trim(), WeightKg = kg, Reps = numbers };
        });
    }
}
