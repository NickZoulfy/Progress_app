using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// One square per day: a column per week, Monday at the top, today in the last column
public class DayCalendar : Control
{
    private const double Cell = 11, Gap = 3, Step = Cell + Gap, Labels = 15;

    // Gives the color and name of everything done on a day
    private readonly Func<string, List<(IBrush Color, string Name)>> _on;

    public DayCalendar(Func<string, List<(IBrush Color, string Name)>> on)
    {
        _on = on;
        Height = Labels + 7 * Step - Gap;
        Margin = new Thickness(0, 10, 0, 0);
        ClipToBounds = true;
    }

    private int Weeks => Math.Max(1, (int)((Bounds.Width + Gap) / Step));

    private DateTime FirstDay
    {
        get
        {
            var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
            return monday.AddDays(-7 * (Weeks - 1));
        }
    }

    public override void Render(DrawingContext context)
    {
        var first = FirstDay;
        var lastLabel = -100.0;

        for (var week = 0; week < Weeks; week++)
        {
            var monday = first.AddDays(week * 7);
            var x = week * Step;

            // Month name above the week where it starts
            if ((week == 0 || monday.Month != monday.AddDays(-7).Month) && x - lastLabel >= 28)
            {
                var name = new FormattedText(monday.ToString("MMM", CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, 9, Ui.Muted);
                context.DrawText(name, new Point(x, 0));
                lastLabel = x;
            }

            for (var weekday = 0; weekday < 7; weekday++)
            {
                var day = monday.AddDays(weekday);
                if (day > DateTime.Today) break;

                var square = new Rect(x, Labels + weekday * Step, Cell, Cell);
                var colors = _on(Habit.DayKey(day)).Select(d => d.Color).Distinct().ToList();
                context.FillRectangle(Ui.Line, square, 2);

                // Several on one day share the square
                for (var i = 0; i < colors.Count; i++)
                {
                    var part = Cell / colors.Count;
                    context.FillRectangle(colors[i],
                        new Rect(square.X + i * part, square.Y, part, Cell), colors.Count == 1 ? 2 : 0);
                }
            }
        }
    }

    // Hovering a square shows its date and what was done
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var at = e.GetPosition(this);
        var week = (int)(at.X / Step);
        var weekday = (int)Math.Floor((at.Y - Labels) / Step);
        var day = FirstDay.AddDays(week * 7 + weekday);
        if (week >= Weeks || weekday is < 0 or > 6 || day > DateTime.Today)
        {
            ToolTip.SetTip(this, null);
            return;
        }

        var lines = _on(Habit.DayKey(day)).Select(d => d.Name);
        ToolTip.SetTip(this, string.Join("\n",
            lines.Prepend(day.ToString("dddd d MMMM", CultureInfo.InvariantCulture))));
    }
}
