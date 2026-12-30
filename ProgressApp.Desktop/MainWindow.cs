using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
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
    private readonly Grid _best = new();
    private readonly Grid _left = new();
    private readonly Grid _middle = new();
    private readonly Grid _right = new();
    private readonly Panel _root = new();
    private readonly WorkoutOverlay _workout;
    private readonly DockPanel _page = new();
    private readonly Border _allNotes = new() { Margin = new Thickness(Gap), IsVisible = false };
    private readonly NotesView _notes;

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
        MinHeight = 720;
        Background = Ui.Background;

        _notes = new NotesView(data.NoteList, _store.Save, SaveSoon, false, () => ShowAllNotes(true));

        // Left column: clock, streaks, notes
        AddRow(_left, Size(data.LeftSizes, 0, 1), 170);
        _left.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_left, Size(data.LeftSizes, 1, 1.7), 290);
        _left.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_left, Size(data.LeftSizes, 2, 1.3), 120);
        Place(_left, Ui.Frame(new ClockView()), row: 0);
        Place(_left, Splitter(GridResizeDirection.Rows), row: 1);
        var streaks = new StreakView(data.Streaks, _store.Save);
        Place(_left, Ui.Card("Streaks", streaks, streaks.AddButton), row: 2);
        Place(_left, Splitter(GridResizeDirection.Rows), row: 3);
        Place(_left, Ui.Card("Notes", _notes), row: 4);

        var goals = new GoalList(data.Goals, _store.Save);

        // Middle column: goals, reading, sleep
        var reading = new ReadingView(data.Reading, _store.Save);
        AddRow(_middle, Size(data.MiddleSizes, 0, 1.1), 180);
        _middle.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_middle, Size(data.MiddleSizes, 1, 0.8), 200);
        _middle.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_middle, Size(data.MiddleSizes, 2, 1.1), 230);
        Place(_middle, Ui.Card("Goal tracker", goals), row: 0);
        Place(_middle, Splitter(GridResizeDirection.Rows), row: 1);
        Place(_middle, Ui.Card(BookTitle(), reading), row: 2);
        Place(_middle, Splitter(GridResizeDirection.Rows), row: 3);
        Place(_middle, Ui.Card("Sleep", new SleepView(data.Sleep, _store.Save)), row: 4);

        // Right column: gym above habits
        var habits = new HabitsView(data.Habits, _store.Save);
        var gym = new GymView(data.Workouts, _store.Save);
        _workout = new WorkoutOverlay(data.Workouts, () =>
        {
            _store.Save();
            gym.Refresh();
        });
        var gymTile = Ui.Card("Gym", gym, gym.AddButton);
        gym.AddButton.Click += (_, _) => _workout.Open(gymTile, gym.AddButton, _root);
        AddRow(_right, Size(data.RightRows, 0, 1), 270);
        _right.RowDefinitions.Add(new RowDefinition(new GridLength(Gap)));
        AddRow(_right, Size(data.RightRows, 1, 1), 180);
        Place(_right, gymTile, row: 0);
        Place(_right, Splitter(GridResizeDirection.Rows), row: 1);
        Place(_right, Ui.Card("Habits", habits, habits.Counter), row: 2);

        // Three columns: left, middle, right
        AddColumn(_columns, Size(data.Columns, 0, 1));
        _columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Gap)));
        AddColumn(_columns, Size(data.Columns, 1, 1.3));
        _columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Gap)));
        AddColumn(_columns, Size(data.Columns, 2, 1.3));

        Place(_columns, _left, column: 0);
        Place(_columns, Splitter(GridResizeDirection.Columns), column: 1);
        Place(_columns, _middle, column: 2);
        Place(_columns, Splitter(GridResizeDirection.Columns), column: 3);
        Place(_columns, _right, column: 4);

        _columns.Margin = new Thickness(Gap);

        // BEST: the inbox on the left, the rest of the space waits for what comes next
        var email = new EmailView(new Gmail(folder, data.InboxEmail), data.OpenGmailEmail);
        AddColumn(_best, Size(data.BestColumns, 0, 1));
        _best.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(Gap)));
        AddColumn(_best, Size(data.BestColumns, 1, 1.2));
        Place(_best, Ui.Card("Email", email, email.OpenButton), column: 0);
        Place(_best, Splitter(GridResizeDirection.Columns), column: 1);
        _best.Margin = new Thickness(Gap);
        _best.IsVisible = false;

        // Home and BEST have tiles. The other tabs are empty until we build them.
        var body = new Panel();
        body.Children.Add(_columns);
        body.Children.Add(_best);
        var topBar = new TopBar(new[] { "Home", "University", "BEST", "Stats" },
            tab =>
            {
                _columns.IsVisible = tab == "Home";
                _best.IsVisible = tab == "BEST";
                if (_best.IsVisible) email.Refresh();
            });

        _page.Children.Add(topBar);
        _page.Children.Add(body);

        _root.Children.Add(_page);
        _root.Children.Add(_allNotes);
        _root.Children.Add(_workout); // on top of everything
        Content = _root;

        // Esc leaves the full notes view
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            if (_workout.IsVisible) _workout.Close();
            else if (_allNotes.IsVisible) ShowAllNotes(false);
        };

        _noteTimer.Tick += (_, _) =>
        {
            _noteTimer.Stop();
            _store.Save();
        };
        Closing += (_, _) => SaveAll();
    }

    // The reading tile's title is the book name, typed straight into it
    private TextBox BookTitle()
    {
        var box = Ui.Bare(new TextBox
        {
            Text = _store.Data.Reading.Book,
            PlaceholderText = "Book name",
            FontSize = 16,
            FontWeight = FontWeight.Bold
        });
        box.TextChanged += (_, _) =>
        {
            _store.Data.Reading.Book = box.Text ?? "";
            SaveSoon();
        };
        return box;
    }

    // Saves shortly after you stop typing
    private void SaveSoon()
    {
        _noteTimer.Stop();
        _noteTimer.Start();
    }

    // Covers the whole window with every note, or goes back to the tiles
    private void ShowAllNotes(bool show)
    {
        if (show)
        {
            var all = new NotesView(_store.Data.NoteList, _store.Save, SaveSoon, true, () => ShowAllNotes(false));
            _allNotes.Child = Ui.Card("Notes", all);
        }
        else
        {
            _allNotes.Child = null;
            _notes.Refresh();
        }
        _allNotes.IsVisible = show;
        _page.IsVisible = !show;
    }

    private void SaveAll()
    {
        var columns = _columns.ColumnDefinitions;
        var rows = _left.RowDefinitions;
        _store.Data.Columns = new[] { columns[0].Width.Value, columns[2].Width.Value, columns[4].Width.Value };
        _store.Data.LeftSizes = new[] { rows[0].Height.Value, rows[2].Height.Value, rows[4].Height.Value };
        var middle = _middle.RowDefinitions;
        var right = _right.RowDefinitions;
        _store.Data.RightRows = new[] { right[0].Height.Value, right[2].Height.Value };
        _store.Data.MiddleSizes = new[] { middle[0].Height.Value, middle[2].Height.Value, middle[4].Height.Value };
        var best = _best.ColumnDefinitions;
        _store.Data.BestColumns = new[] { best[0].Width.Value, best[2].Width.Value };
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
