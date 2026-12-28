using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// Note rectangles, newest first. "big" is the full window view.
public class NotesView : DockPanel
{
    private readonly List<Note> _notes;
    private readonly Action _save;
    private readonly Action _saveSoon;
    private readonly bool _big;
    private readonly Panel _list;
    private readonly ScrollViewer _scroll;

    public NotesView(List<Note> notes, Action save, Action saveSoon, bool big, Action toggle)
    {
        (_notes, _save, _saveSoon, _big) = (notes, save, saveSoon, big);

        // Full view: side by side. Tile: one under the other.
        _list = big ? new WrapPanel() : new StackPanel { Spacing = 8 };
        _scroll = new ScrollViewer
        {
            Content = _list,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        var bottom = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 6, 0, 0) };
        var size = Ui.SmallButton(big ? "⤡ Back" : "⤢", toggle);
        ToolTip.SetTip(size, big ? "Back to the tiles (Esc)" : "Show all notes");
        bottom.Children.Add(size);
        if (big) bottom.Children.Add(Ui.SmallButton("Add note", Add));

        SetDock(bottom, Dock.Bottom);
        Children.Add(bottom);
        Children.Add(_scroll);
        Refresh();
    }

    public void Refresh()
    {
        // There is always a rectangle to write in
        if (_notes.Count == 0) _notes.Add(new Note());

        _list.Children.Clear();
        for (var i = 0; i < _notes.Count; i++)
        {
            _list.Children.Add(Rectangle(_notes[i]));

            // In the tile, the button sits under the newest note
            if (i == 0 && !_big)
            {
                var add = Ui.SmallButton("Add note", Add);
                add.HorizontalAlignment = HorizontalAlignment.Left;
                _list.Children.Add(add);
            }
        }
    }

    private void Add()
    {
        // No point stacking empty notes
        if (_notes.Count == 0 || !_notes[0].IsEmpty)
        {
            _notes.Insert(0, new Note());
            _save();
            Refresh();
        }
        _scroll.Offset = default;
    }

    private Control Rectangle(Note note)
    {
        var title = Ui.Bare(new TextBox
        {
            Text = note.Title,
            PlaceholderText = "Title",
            FontSize = 14,
            FontWeight = FontWeight.Bold
        });
        title.TextChanged += (_, _) =>
        {
            note.Title = title.Text ?? "";
            _saveSoon();
        };

        var body = Ui.Bare(new TextBox
        {
            Text = note.Text,
            PlaceholderText = "Write anything...",
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = VerticalAlignment.Top
        });
        body.MinHeight = 28;
        body.TextChanged += (_, _) =>
        {
            note.Text = body.Text ?? "";
            _saveSoon();
        };

        // Deleting takes two clicks, so a note is not lost by accident
        var sure = false;
        Button delete = null!;
        delete = Ui.SmallButton("×", () =>
        {
            if (!sure && !note.IsEmpty)
            {
                sure = true;
                delete.Content = "Delete?";
                return;
            }
            _notes.Remove(note);
            _save();
            Refresh();
        });
        delete.Padding = new Thickness(6, 0);
        delete.LostFocus += (_, _) =>
        {
            sure = false;
            delete.Content = "×";
        };

        var header = new DockPanel();
        SetDock(delete, Dock.Right);
        header.Children.Add(delete);
        header.Children.Add(title);

        var line = new Border { Height = 1, Background = Ui.Line, Margin = new Thickness(0, 4) };

        var content = new DockPanel();
        SetDock(header, Dock.Top);
        SetDock(line, Dock.Top);
        content.Children.Add(header);
        content.Children.Add(line);
        content.Children.Add(body);

        var box = new Border
        {
            Background = Ui.Field,
            BorderBrush = Ui.Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 5),
            Child = content
        };
        if (_big)
        {
            box.Width = 360;
            box.Height = 300;
            box.Margin = new Thickness(0, 0, 10, 10);
        }
        return box;
    }
}
