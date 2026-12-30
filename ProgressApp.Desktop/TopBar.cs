using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace ProgressApp.Desktop;

// Logo on the left, tabs in the middle, time on the right
public class TopBar : Border
{
    private readonly List<Button> _tabs = new();
    private readonly TextBlock _time = Ui.Label("", 15, bold: true);

    public TopBar(string[] tabs, Action<string> picked)
    {
        Height = 40;
        Margin = new Thickness(8, 8, 8, 0);
        Padding = new Thickness(12, 0);
        Background = Ui.Tile;
        BorderBrush = Ui.Line;
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(14);
        DockPanel.SetDock(this, Dock.Top);

        var middle = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 4,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var name in tabs)
        {
            var tab = Ui.SmallButton(name, () => { });
            tab.MinWidth = 92;
            tab.Click += (_, _) =>
            {
                Highlight(tab);
                picked(name);
            };
            _tabs.Add(tab);
            middle.Children.Add(tab);
        }
        Highlight(_tabs[0]);

        var logo = new Logo { Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Left };
        _time.HorizontalAlignment = HorizontalAlignment.Right;

        // Equal space on both sides keeps the tabs exactly in the middle
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*") };
        Grid.SetColumn(middle, 1);
        Grid.SetColumn(_time, 2);
        grid.Children.Add(logo);
        grid.Children.Add(middle);
        grid.Children.Add(_time);
        Child = grid;

        Tick();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
    }

    private void Tick() => _time.Text = DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture);

    private void Highlight(Button chosen)
    {
        foreach (var tab in _tabs)
        {
            tab.Background = tab == chosen ? Ui.Line : Brushes.Transparent;
            tab.Foreground = tab == chosen ? Ui.Text : Ui.Muted;
        }
    }
}

// The app's mark: three rising steps on a rounded square
public class Logo : Control
{
    public override void Render(DrawingContext context)
    {
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var unit = size / 24;
        context.FillRectangle(Ui.Accent, new Rect(0, 0, size, size), (float)(7 * unit));

        double[] heights = { 6, 10, 14 };
        for (var i = 0; i < heights.Length; i++)
            context.FillRectangle(Ui.Background,
                new Rect((5 + i * 5) * unit, (19 - heights[i]) * unit, 4 * unit, heights[i] * unit), (float)unit);
    }
}
