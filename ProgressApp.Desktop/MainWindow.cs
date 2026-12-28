using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

public class MainWindow : Window
{
    private const double Gap = 8; // space between tiles, drag it to resize

    private readonly Store _store;
    private readonly DispatcherTimer _noteTimer = new() { Interval = TimeSpan.FromMilliseconds(600) };
    private readonly Grid _columns = new();
    private readonly Grid _left = new();

    public MainWindow()
    {
        var folder = Environment.GetEnvironmentVariable("PROGRESS_APP_DATA")
                     ?? Path.Combine(AppContext.BaseDirectory, "data");
        _store = new Store(folder);
        var data = _store.Data;

        Title = "Progress";
        Width = 1200;
        Height = 750;
        MinWidth = 900;
        MinHeight = 560;
        Background = Ui.Background;

        // Left column: clock above notes
        AddRow(_left, Size(data.LeftRows, 0, 1), 120);
        _left.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_left, Size(data.LeftRows, 1, 2), 200);
        Place(_left, Ui.Card("Clock", new ClockView()), row: 0);
        Place(_left, Splitter(GridResizeDirection.Rows), row: 1);
        Place(_left, Ui.Card("Notes", Notes()), row: 2);

        // Three columns: left, goals, gym
        AddColumn(_columns, Size(data.Columns, 0, 1));
        _columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Gap)));
        AddColumn(_columns, Size(data.Columns, 1, 1.3));
        _columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Gap)));
        AddColumn(_columns, Size(data.Columns, 2, 1.3));

        var goals = new GoalList(data.Goals, _store.Save, "New goal", "", 1);
        var gym = new GoalList(data.Gym, _store.Save, "Exercise, e.g. Bench press", "kg", 2.5);

        Place(_columns, _left, column: 0);
        Place(_columns, Splitter(GridResizeDirection.Columns), column: 1);
        Place(_columns, Ui.Card("Goal tracker", goals), column: 2);
        Place(_columns, Splitter(GridResizeDirection.Columns), column: 3);
        Place(_columns, Ui.Card("Gym goals", gym), column: 4);

        _columns.Margin = new Thickness(Gap);
        Content = _columns;

        _noteTimer.Tick += (_, _) =>
        {
            _noteTimer.Stop();
            _store.Save();
        };
        Closing += (_, _) => SaveAll();
    }

    private TextBox Notes()
    {
        var box = new TextBox
        {
            Text = _store.Data.Notes,
            PlaceholderText = "Write anything...",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinWidth = 0
        };
        // Saves shortly after you stop typing
        box.TextChanged += (_, _) =>
        {
            _store.Data.Notes = box.Text ?? "";
            _noteTimer.Stop();
            _noteTimer.Start();
        };
        return box;
    }

    private void SaveAll()
    {
        var columns = _columns.ColumnDefinitions;
        var rows = _left.RowDefinitions;
        _store.Data.Columns = new[] { columns[0].Width.Value, columns[2].Width.Value, columns[4].Width.Value };
        _store.Data.LeftRows = new[] { rows[0].Height.Value, rows[2].Height.Value };
        _store.Save();
    }

    private static double Size(double[] saved, int index, double fallback) =>
        saved.Length > index && saved[index] > 0 ? saved[index] : fallback;

    private static void AddColumn(Grid grid, double size) =>
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(size, GridUnitType.Star)) { MinWidth = 240 });

    private static void AddRow(Grid grid, double size, double minimum) =>
        grid.RowDefinitions.Add(new RowDefinition(new GridLength(size, GridUnitType.Star)) { MinHeight = minimum });

    private static GridSplitter Splitter(GridResizeDirection direction) => new()
    {
        ResizeDirection = direction,
        Background = Brushes.Transparent
    };

    private static void Place(Grid grid, Control control, int row = 0, int column = 0)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        grid.Children.Add(control);
    }
}
