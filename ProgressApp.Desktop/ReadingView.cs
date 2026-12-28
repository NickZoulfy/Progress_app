using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Today's pages, the month's progress and the buttons
public class ReadingView : StackPanel
{
    private readonly Reading _reading;
    private readonly Action _save;
    private readonly TextBlock _pages = Ui.Label("", 24, bold: true);
    private readonly TextBlock _overflow = Ui.Label("overflow!", 12, Ui.Accent, bold: true);
    private readonly ProgressBar _month = new()
    {
        MinWidth = 0,
        Height = 10,
        Foreground = Ui.Accent,
        Background = Ui.Line
    };
    private DateTime _today = DateTime.Today;

    public ReadingView(Reading reading, Action save)
    {
        (_reading, _save) = (reading, save);
        Spacing = 8;

        var today = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        today.Children.Add(_pages);
        today.Children.Add(_overflow);

        var caption = Ui.Label("monthly progress", 11, Ui.Muted);
        caption.HorizontalAlignment = HorizontalAlignment.Center;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        foreach (var (text, pages) in new[] { ("-5", -5), ("-1", -1), ("+1", 1), ("+5", 5) })
        {
            var button = Ui.SmallButton(text, () => Change(pages));
            button.MinWidth = 48;
            buttons.Children.Add(button);
        }

        Children.Add(today);
        Children.Add(_month);
        Children.Add(caption);
        Children.Add(buttons);
        Refresh();

        // Starts the new day if the app stays open past midnight
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        timer.Tick += (_, _) =>
        {
            if (_today != DateTime.Today) Refresh();
        };
        timer.Start();
    }

    private void Change(int pages)
    {
        _reading.Add(DateTime.Today, pages);
        _save();
        Refresh();
    }

    private void Refresh()
    {
        _today = DateTime.Today;
        var pages = _reading.On(_today);
        _pages.Text = $"{pages} / {Reading.DailyGoal} pages";
        _overflow.IsVisible = pages > Reading.DailyGoal;

        _month.Maximum = Reading.MonthGoal(_today);
        _month.Value = _reading.MonthTotal(_today); // the bar stops at full
    }
}
