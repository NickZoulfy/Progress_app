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

public class AppData
{
    public string Notes { get; set; } = "";
    public List<Goal> Goals { get; set; } = new();
    public List<Goal> Gym { get; set; } = new();

    // Tile sizes, as proportions
    public double[] Columns { get; set; } = { 1, 1.3, 1.3 };
    public double[] LeftRows { get; set; } = { 1, 2 };

    public DateTime UpdatedUtc { get; set; }
}
