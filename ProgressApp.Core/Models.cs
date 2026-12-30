namespace ProgressApp.Core;

public class Goal
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public double Current { get; set; }
    public double Target { get; set; } = 1;
    public double Step { get; set; } = 1;
    public string Unit { get; set; } = "";

    // 0 to 1
    public double Progress => Target <= 0 ? 0 : Math.Clamp(Current / Target, 0, 1);

    public void Change(double steps) => Current = Math.Max(0, Current + steps * Step);
}

public class Habit
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";

    // Chosen color like "#a85660" (used by streaks)
    public string Color { get; set; } = "";

    // Days it was ticked, like "2026-12-29"
    public HashSet<string> Done { get; set; } = new();

    private static readonly int[] Milestones = { 7, 14, 30, 60, 100, 200, 365 };

    public static string DayKey(DateTime day) =>
        day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public bool IsDone(DateTime day) => Done.Contains(DayKey(day));

    // Days in a row. Until today is over, yesterday's streak still counts.
    public int Streak(DateTime today)
    {
        var day = IsDone(today) ? today : today.AddDays(-1);
        var count = 0;
        while (IsDone(day))
        {
            count++;
            day = day.AddDays(-1);
        }
        return count;
    }

    // The next number to aim for; after a year, every further year
    public static int NextMilestone(int streak)
    {
        foreach (var milestone in Milestones)
            if (streak < milestone) return milestone;
        return (streak / 365 + 1) * 365;
    }
}

public class Reading
{
    public const int DailyGoal = 10;
    public const int DailyLimit = 20;

    public string Book { get; set; } = "";

    // Pages read per day, keyed like "2026-12-29"
    public Dictionary<string, int> Pages { get; set; } = new();

    public int On(DateTime day) => Pages.GetValueOrDefault(Habit.DayKey(day));

    public void Add(DateTime day, int pages) =>
        Pages[Habit.DayKey(day)] = Math.Clamp(On(day) + pages, 0, DailyLimit);

    public static int MonthGoal(DateTime day) => DateTime.DaysInMonth(day.Year, day.Month) * DailyGoal;

    public int MonthTotal(DateTime day) =>
        Enumerable.Range(1, DateTime.DaysInMonth(day.Year, day.Month))
            .Sum(d => On(new DateTime(day.Year, day.Month, d)));
}

public class Note
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";

    public bool IsEmpty => string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Text);
}

// One exercise in a gym or home workout
public class Lift
{
    public string Name { get; set; } = "";
    public double? WeightKg { get; set; }   // empty for bodyweight
    public List<int> Reps { get; set; } = new(); // one number per set
}

public class Workout
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Day { get; set; } = "";   // like "2026-12-29"
    public string Type { get; set; } = "";  // "Gym", "Home workout" or "Exercise"

    // Optional name for a gym or home workout
    public string Title { get; set; } = "";

    // What the list shows
    public string DisplayTitle =>
        !string.IsNullOrWhiteSpace(Title) ? Title
        : !string.IsNullOrWhiteSpace(Name) ? Name
        : string.Join(", ", Lifts.Select(l => l.Name));

    // Gym and home workouts
    public List<Lift> Lifts { get; set; } = new();

    // Exercise (biking, climbing...)
    public string Name { get; set; } = "";
    public double Minutes { get; set; }
    public string Tag { get; set; } = "";
}

public class AppData
{
    // The old single note, moved into NoteList when loading
    public string Notes { get; set; } = "";

    // Newest first
    public List<Note> NoteList { get; set; } = new();
    public List<Goal> Goals { get; set; } = new();
    public List<Goal> Gym { get; set; } = new();

    // Hours slept per day, keyed like "2026-12-29"
    public Dictionary<string, double> Sleep { get; set; } = new();

    public List<Habit> Habits { get; set; } = new();

    public List<Habit> Streaks { get; set; } = new();

    public Reading Reading { get; set; } = new();

    public List<Workout> Workouts { get; set; } = new();

    // The inbox shown in the BEST tab, and the account the Open Gmail button opens
    public string InboxEmail { get; set; } = "nikolaszoulf@gmail.com";
    public string OpenGmailEmail { get; set; } = "nick.zoulfikiaroglou@best-eu.org";

    // Tile sizes, as proportions
    public double[] BestColumns { get; set; } = { 1, 1.2 };
    public double[] Columns { get; set; } = { 1, 1.3, 1.3 };
    public double[] RightRows { get; set; } = { 1, 1 };
    public double[] LeftSizes { get; set; } = { 1, 1.6, 2 };
    public double[] MiddleSizes { get; set; } = { 1.1, 0.8, 1.1 };

    public DateTime UpdatedUtc { get; set; }
}
