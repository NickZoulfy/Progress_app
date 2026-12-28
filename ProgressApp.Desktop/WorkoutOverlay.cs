using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// The gym tile flies to the middle, three circles grow out of the big one,
// and choosing one opens its form.
public class WorkoutOverlay : Canvas
{
    private const double PanelWidth = 640, PanelHeight = 520;
    private const double BigSize = 150, SmallSize = 118, Reach = 172;
    private const double Duration = 650; // milliseconds

    // Name and direction of each small circle (degrees, 0 is to the right)
    private static readonly (string Type, string Label, double Angle)[] Choices =
    {
        ("Gym", "Gym", -90),
        ("Home workout", "Home\nworkout", 150),
        ("Exercise", "Exercise", 30)
    };

    private readonly List<Workout> _workouts;
    private readonly Action _save;
    private readonly Border _panel;
    private readonly Border _big;
    private readonly List<Line> _lines = new();
    private readonly List<Border> _small = new();
    private readonly Border _form = new() { Padding = new Thickness(20), IsVisible = false };
    private readonly Button _close;

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(15) };
    private readonly Stopwatch _clock = new();
    private double _time;       // 0 closed, 1 fully open
    private bool _closing;
    private Rect _fromPanel;    // where the tile and its circle are on screen
    private Rect _fromCircle;

    public WorkoutOverlay(List<Workout> workouts, Action save)
    {
        (_workouts, _save) = (workouts, save);
        IsVisible = false;

        _panel = Ui.Frame(_form);
        _panel.Padding = new Thickness(0);
        _panel.BorderBrush = Ui.Accent;
        Children.Add(_panel);

        foreach (var _ in Choices)
        {
            var line = new Line { Stroke = Ui.Accent, StrokeThickness = 3 };
            _lines.Add(line);
            Children.Add(line);
        }

        foreach (var (type, label, _) in Choices)
        {
            var circle = Circle(label, SmallSize, 15);
            circle.Cursor = new Cursor(StandardCursorType.Hand);
            circle.PointerEntered += (_, _) => circle.Background = Ui.Line;
            circle.PointerExited += (_, _) => circle.Background = Ui.Field;
            circle.PointerPressed += (_, _) => ShowForm(type);
            _small.Add(circle);
            Children.Add(circle);
        }

        _big = Circle("Add a\nworkout", BigSize, 18);
        Children.Add(_big);

        _close = Ui.SmallButton("×", Close);
        Children.Add(_close);

        // Clicking the dark area closes, but not while you are filling in a form
        PointerPressed += (_, e) =>
        {
            if (ReferenceEquals(e.Source, this) && !_form.IsVisible) Close();
        };
        SizeChanged += (_, _) => { if (IsVisible) Arrange(_time); };
        _timer.Tick += (_, _) => Step();
    }

    private static Border Circle(string text, double size, double font) => new()
    {
        Width = size,
        Height = size,
        CornerRadius = new CornerRadius(size / 2),
        Background = Ui.Field,
        BorderBrush = Ui.Accent,
        BorderThickness = new Thickness(3),
        RenderTransformOrigin = RelativePoint.Center,
        Child = new TextBlock
        {
            Text = text,
            FontSize = font,
            FontWeight = FontWeight.Bold,
            Foreground = Ui.Text,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        }
    };

    public void Open(Control tile, Control circle, Visual root)
    {
        Rect Where(Control c) => new(c.TranslatePoint(default, root) ?? default, c.Bounds.Size);
        _fromPanel = Where(tile);
        // The circle may be shrunk by its box, so measure both corners
        var corner = circle.TranslatePoint(default, root) ?? default;
        var far = circle.TranslatePoint(new Point(circle.Bounds.Width, circle.Bounds.Height), root) ?? default;
        _fromCircle = new Rect(corner, far);

        _form.IsVisible = false;
        _closing = false;
        IsVisible = true;
        Arrange(_time = 0);
        Start();
    }

    public void Close()
    {
        if (_closing) return;
        _closing = true;
        _form.IsVisible = false;
        Start();
    }

    private void Start()
    {
        _clock.Restart();
        _timer.Start();
    }

    private void Step()
    {
        var passed = _clock.Elapsed.TotalMilliseconds / Duration;
        _clock.Restart();
        _time = Math.Clamp(_time + (_closing ? -passed * 1.6 : passed), 0, 1);
        Arrange(_time);

        if (_closing && _time <= 0)
        {
            _timer.Stop();
            IsVisible = false;
        }
        else if (!_closing && _time >= 1) _timer.Stop();
    }

    // Smooth start and stop
    private static double Ease(double x) => x < 0.5 ? 4 * x * x * x : 1 - Math.Pow(-2 * x + 2, 3) / 2;

    // Goes a little too far, then settles
    private static double Pop(double x) => 1 + 2.7 * Math.Pow(x - 1, 3) + 1.7 * Math.Pow(x - 1, 2);

    private static double Mix(double a, double b, double t) => a + (b - a) * t;

    private static void Put(Control control, double x, double y, double width, double height)
    {
        control.Width = width;
        control.Height = height;
        SetLeft(control, x);
        SetTop(control, y);
    }

    // Places everything for one moment of the animation
    private void Arrange(double time)
    {
        var width = Bounds.Width > 0 ? Bounds.Width : (Parent as Control)?.Bounds.Width ?? PanelWidth;
        var height = Bounds.Height > 0 ? Bounds.Height : (Parent as Control)?.Bounds.Height ?? PanelHeight;

        // First the tile zooms to the middle
        var zoom = Ease(Math.Clamp(time / 0.6, 0, 1));
        var panelWidth = Math.Min(PanelWidth, width - 24);
        var panelHeight = Math.Min(PanelHeight, height - 24);
        var x = Mix(_fromPanel.X, (width - panelWidth) / 2, zoom);
        var y = Mix(_fromPanel.Y, (height - panelHeight) / 2, zoom);
        var w = Mix(_fromPanel.Width, panelWidth, zoom);
        var h = Mix(_fromPanel.Height, panelHeight, zoom);
        Put(_panel, x, y, w, h);
        Background = new SolidColorBrush(Colors.Black, 0.75 * zoom);

        var centerX = Mix(_fromCircle.Center.X, width / 2, zoom);
        var centerY = Mix(_fromCircle.Center.Y, height / 2, zoom);
        var bigSize = Mix(_fromCircle.Width, BigSize, zoom);
        Put(_big, centerX - bigSize / 2, centerY - bigSize / 2, bigSize, bigSize);
        _big.CornerRadius = new CornerRadius(bigSize / 2);
        _big.IsVisible = !_form.IsVisible;

        // Then the small circles grow out of it, one after the other
        for (var i = 0; i < Choices.Length; i++)
        {
            var part = Math.Clamp((time - 0.45 - i * 0.07) / 0.4, 0, 1);
            var pop = Pop(part);
            var angle = Choices[i].Angle * Math.PI / 180;
            var cx = centerX + Math.Cos(angle) * Reach * pop;
            var cy = centerY + Math.Sin(angle) * Reach * pop;

            var circle = _small[i];
            Put(circle, cx - SmallSize / 2, cy - SmallSize / 2, SmallSize, SmallSize);
            circle.RenderTransform = new ScaleTransform(0.2 + 0.8 * pop, 0.2 + 0.8 * pop);
            circle.IsVisible = part > 0 && !_form.IsVisible;

            _lines[i].StartPoint = new Point(centerX, centerY);
            _lines[i].EndPoint = new Point(cx, cy);
            _lines[i].IsVisible = circle.IsVisible;
        }

        SetLeft(_close, x + w - 46);
        SetTop(_close, y + 12);
        _close.IsVisible = time >= 1;
    }

    private void ShowForm(string type)
    {
        if (_time < 1 || _closing) return;
        _form.Child = new WorkoutForm(type,
            back: () => { _form.IsVisible = false; Arrange(_time); },
            done: workout =>
            {
                _workouts.Add(workout);
                _save();
                Close();
            });
        _form.IsVisible = true;
        Arrange(_time);
    }
}
