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

    // Workout colors, kept soft
    public static readonly IBrush GymRed = Brush.Parse("#a85660");
    public static readonly IBrush HomeBlue = Brush.Parse("#5575b0");
    public static readonly IBrush ExerciseGreen = Brush.Parse("#579168");

    public static IBrush WorkoutColor(string type) => type switch
    {
        "Gym" => GymRed,
        "Home workout" => HomeBlue,
        _ => ExerciseGreen
    };

    public static TextBlock Label(string text, double size = 13, IBrush? color = null, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = color ?? Text,
        FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };

    // A text box without a frame or background, to type straight onto a tile
    public static TextBox Bare(TextBox box)
    {
        box.Background = Brushes.Transparent;
        box.BorderThickness = new Thickness(0);
        box.Padding = new Thickness(0);
        box.MinWidth = 0;
        box.MinHeight = 0;
        box.Resources["TextControlBackgroundPointerOver"] = Brushes.Transparent;
        box.Resources["TextControlBackgroundFocused"] = Brushes.Transparent;
        box.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
        return box;
    }

    // An empty space in the "add" row at the end of a list
    public static TextBox Blank(string placeholder) => new()
    {
        PlaceholderText = placeholder,
        MinWidth = 0,
        MinHeight = 30,
        CornerRadius = new CornerRadius(8),
        BorderBrush = Line,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    // Pressing Enter in any of the boxes does the same as the Add button
    public static void OnEnter(Action action, params TextBox[] boxes)
    {
        foreach (var box in boxes)
            box.KeyDown += (_, e) =>
            {
                if (e.Key != Avalonia.Input.Key.Enter) return;
                e.Handled = true;
                action();
            };
    }

    // A list that scrolls when it does not fit its tile
    public static ScrollViewer Scrolling(Control list) => new()
    {
        Content = new Border { Padding = new Thickness(0, 0, 10, 0), Child = list },
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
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

    public static Border Card(string title, Control content, Control? corner = null) =>
        Card(Label(title, 16, bold: true), content, corner);

    public static Border Card(Control heading, Control content, Control? corner = null)
    {
        heading.Margin = new Thickness(0, 0, 0, 12);

        // The title, with an optional extra in the top right corner
        var header = new DockPanel();
        if (corner is not null)
        {
            corner.Margin = new Thickness(0, 0, 0, 12);
            DockPanel.SetDock(corner, Dock.Right);
            header.Children.Add(corner);
        }
        header.Children.Add(heading);
        DockPanel.SetDock(header, Dock.Top);

        var panel = new DockPanel();
        panel.Children.Add(header);
        panel.Children.Add(content);

        return Frame(panel);
    }

    // The rounded tile itself, without a title
    public static Border Frame(Control content)
    {
        return new Border
        {
            Background = Tile,
            BorderBrush = Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(16),
            ClipToBounds = true,
            Child = content
        };
    }
}
