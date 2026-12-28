using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace ProgressApp.Desktop;

// The gym tile: one big round button
public class GymView : Viewbox
{
    public event Action? AddPressed;

    public Border Circle { get; }

    public GymView()
    {
        Circle = new Border
        {
            Width = 170,
            Height = 170,
            CornerRadius = new CornerRadius(85),
            Background = Ui.Field,
            BorderBrush = Ui.Accent,
            BorderThickness = new Thickness(3),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = new TextBlock
            {
                Text = "Add a\nworkout",
                FontSize = 20,
                FontWeight = FontWeight.Bold,
                Foreground = Ui.Text,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Circle.PointerEntered += (_, _) => Circle.Background = Ui.Line;
        Circle.PointerExited += (_, _) => Circle.Background = Ui.Field;
        Circle.PointerPressed += (_, _) => AddPressed?.Invoke();

        StretchDirection = Avalonia.Media.StretchDirection.DownOnly;
        Child = Circle;
    }
}
