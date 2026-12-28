using System.Text.Json;

namespace ProgressApp.Core;

public class Store
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _file;

    public AppData Data { get; }

    public Store(string folder)
    {
        Directory.CreateDirectory(folder);
        _file = Path.Combine(folder, "data.json");
        Data = Load();

        // Notes written before there were several of them
        if (!string.IsNullOrWhiteSpace(Data.Notes))
        {
            Data.NoteList.Add(new Note { Text = Data.Notes });
            Data.Notes = "";
        }
    }

    private AppData Load()
    {
        if (!File.Exists(_file)) return new AppData();
        try
        {
            return JsonSerializer.Deserialize<AppData>(File.ReadAllText(_file)) ?? new AppData();
        }
        catch (JsonException)
        {
            // Keep the unreadable file instead of overwriting it
            File.Copy(_file, $"{_file}.broken-{DateTime.Now:yyyyMMdd-HHmmss}", true);
            return new AppData();
        }
    }

    public void Save()
    {
        Data.UpdatedUtc = DateTime.UtcNow;
        var temp = _file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Data, Options));
        File.Move(temp, _file, true);
    }
}
