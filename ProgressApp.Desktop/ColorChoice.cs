using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace ProgressApp.Desktop;

// Ready-made colors, plus a box for any other one as a hex code
public class ColorChoice : StackPanel
{
    public static readonly string[] Palette =
    {
        "#a85660", "#b8754a", "#b09a4e", "#579168", "#4a9396",
        "#5575b0", "#7a68b0", "#a35d8f", "#8a8a8a", "#89b4fa"
    };

    private readonly List<(string Hex, Border Swatch)> _swatches = new();
    private readonly TextBox _hex = Ui.Blank("#rrggbb");

    public string Selected { get; private set; }

    public ColorChoice(string current, Action<string>? changed = null)
    {
        Selected = current;
        Spacing = 8;

        var grid = new WrapPanel { Width = 160 };
        foreach (var color in Palette)
        {
            var swatch = new Border
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(4),
                CornerRadius = new CornerRadius(12),
                Background = Brush.Parse(color),
                BorderBrush = Ui.Text,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            swatch.PointerPressed += (_, _) => Pick(color, changed);
            _swatches.Add((color, swatch));
            grid.Children.Add(swatch);
        }

        _hex.Width = 160;
        _hex.MaxLength = 7;
        Ui.OnEnter(() =>
        {
            var text = _hex.Text?.Trim() ?? "";
            if (!text.StartsWith('#')) text = "#" + text;
            if (text.Length == 7 && Color.TryParse(text, out _)) Pick(text.ToLowerInvariant(), changed);
        }, _hex);

        Children.Add(grid);
        Children.Add(Ui.Label("Own color: type a code, press Enter", 10, Ui.Muted));
        Children.Add(_hex);
        Mark();
    }

    public static IBrush Brushed(string hex) =>
        Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : Ui.Accent;

    private void Pick(string hex, Action<string>? changed)
    {
        Selected = hex;
        Mark();
        changed?.Invoke(hex);
    }

    // A white ring around the chosen one
    private void Mark()
    {
        foreach (var (hex, swatch) in _swatches)
            swatch.BorderThickness = new Thickness(hex == Selected ? 2 : 0);
        if (!Palette.Contains(Selected)) _hex.Text = Selected;
    }
}
