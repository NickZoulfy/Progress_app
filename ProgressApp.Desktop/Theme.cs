using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ProgressApp.Desktop;

// All colors and shared looks are here, so restyling happens in one place
public static class Ui
{
    public static readonly IBrush Background = Brush.Parse("#000000");
    public static readonly IBrush Tile = Brush.Parse("#0d0d0d");
    public static readonly IBrush Line = Brush.Parse("#262626");
    public static readonly IBrush Field = Brush.Parse("#1a1a1a");
    public static readonly IBrush Text = Brush.Parse("#ffffff");
    public static readonly IBrush Muted = Brush.Parse("#9a9a9a");
    public static readonly IBrush Accent = Brush.Parse("#89b4fa");

    public static TextBlock Label(string text, double size = 13, IBrush? color = null, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = color ?? Text,
        FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };

    public static Button SmallButton(string text, Action click)
    {
        var button = new Button
        {
            Content = text,
            Background = Field,
            Foreground = Text,
            CornerRadius = new CornerRadius(8),
            MinWidth = 30,
            Padding = new Thickness(10, 4),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        button.Click += (_, _) => click();
        return button;
    }

    public static Border Card(string title, Control content)
    {
        var heading = Label(title, 16, bold: true);
        heading.Margin = new Thickness(0, 0, 0, 12);
        DockPanel.SetDock(heading, Dock.Top);

        var panel = new DockPanel();
        panel.Children.Add(heading);
        panel.Children.Add(content);

        return new Border
        {
            Background = Tile,
            BorderBrush = Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16),
            ClipToBounds = true,
            Child = panel
        };
    }
}
