using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using ProgressApp.Core;

namespace ProgressApp.Desktop;

// The inbox. Checks for new mail every minute while the app is open.
public class EmailView : DockPanel
{
    private readonly Gmail _gmail;
    private readonly TextBlock _status = Ui.Label("", 11, Ui.Muted);
    private readonly Border _body = new();
    private CancellationTokenSource? _signingIn;
    private List<Mail>? _mails;
    private bool _loading;

    public Button OpenButton { get; }

    public EmailView(Gmail gmail, string openAddress)
    {
        _gmail = gmail;
        OpenButton = Ui.SmallButton("Open Gmail", () =>
            OpenInBrowser($"https://mail.google.com/mail/?authuser={Uri.EscapeDataString(openAddress)}"));
        OpenButton.VerticalAlignment = VerticalAlignment.Top;

        _status.TextWrapping = TextWrapping.Wrap;
        _status.Margin = new Thickness(0, 8, 0, 0);
        SetDock(_status, Dock.Bottom);
        Children.Add(_status);
        Children.Add(_body);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        timer.Tick += (_, _) => _ = LoadAsync();
        timer.Start();

        Show();
        _ = LoadAsync();
    }

    // Also called when you switch to the tab
    public void Refresh()
    {
        if (_mails is null && _signingIn is null) Show();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_loading || _signingIn is not null || !_gmail.HasClient || !_gmail.IsSignedIn) return;
        _loading = true;
        if (_mails is null) _status.Text = "Loading your inbox…";
        try
        {
            _mails = await _gmail.InboxAsync();
            _status.Text = $"{_gmail.Address}  •  updated {DateTime.Now:HH:mm}";
            Show();
        }
        catch (SignedOutException e)
        {
            _mails = null;
            _status.Text = e.Message;
            Show();
        }
        catch (Exception e)
        {
            // Offline or Google is unhappy: keep what is on screen and try again later
            _status.Text = e is TaskCanceledException ? "Gmail took too long to answer." : e.Message;
        }
        finally
        {
            _loading = false;
        }
    }

    private void Show()
    {
        if (!_gmail.HasClient) _body.Child = SetupSteps();
        else if (!_gmail.IsSignedIn) _body.Child = SignInPrompt();
        else if (_mails is null) _body.Child = null;
        else if (_mails.Count == 0) _body.Child = Centered(Ui.Label("Your inbox is empty", 13, Ui.Muted));
        else ShowMails(_mails);
    }

    private void ShowMails(List<Mail> mails)
    {
        // Keep the place you scrolled to when the list updates
        var offset = (_body.Child as ScrollViewer)?.Offset ?? default;
        var list = new StackPanel();
        foreach (var mail in mails) list.Children.Add(Row(mail));
        var scroll = Ui.Scrolling(list);
        _body.Child = scroll;
        Dispatcher.UIThread.Post(() => scroll.Offset = offset, DispatcherPriority.Loaded);
    }

    private static Control Row(Mail mail)
    {
        var time = Ui.Label(When(mail.Received), 11, mail.Unread ? Ui.Accent : Ui.Muted, mail.Unread);
        time.Margin = new Thickness(8, 0, 0, 0);
        DockPanel.SetDock(time, Dock.Right);

        var top = new DockPanel();
        top.Children.Add(time);
        top.Children.Add(Ui.Label(OneLine(mail.From), 13, mail.Unread ? Ui.Text : Ui.Muted, mail.Unread));

        var lines = new StackPanel { Spacing = 2 };
        lines.Children.Add(top);
        lines.Children.Add(Ui.Label(OneLine(mail.Subject), 13, mail.Unread ? Ui.Text : Ui.Muted, mail.Unread));
        lines.Children.Add(Ui.Label(OneLine(mail.Preview), 12, Ui.Muted));

        return new Border
        {
            BorderBrush = Ui.Line,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 8),
            Child = lines
        };
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ");

    private static string When(DateTime time)
    {
        var culture = CultureInfo.InvariantCulture;
        if (time.Date == DateTime.Today) return time.ToString("HH:mm", culture);
        return time.ToString(time.Year == DateTime.Today.Year ? "d MMM" : "d MMM yyyy", culture);
    }

    private Control SignInPrompt()
    {
        var button = Ui.SmallButton("Sign in with Google", () => _ = SignInAsync());
        button.HorizontalAlignment = HorizontalAlignment.Center;
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Wrapped($"Sign in as {_gmail.Address} to see your inbox here.", Ui.Muted, centered: true));
        panel.Children.Add(button);
        return Centered(panel);
    }

    private async Task SignInAsync()
    {
        if (_signingIn is not null) return;
        using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        _signingIn = cancel;

        var stop = Ui.SmallButton("Cancel", () => cancel.Cancel());
        stop.HorizontalAlignment = HorizontalAlignment.Center;
        var waiting = new StackPanel { Spacing = 10 };
        waiting.Children.Add(Wrapped("Finish signing in on the page that opened in your browser.", Ui.Muted, centered: true));
        waiting.Children.Add(stop);
        _body.Child = Centered(waiting);
        _status.Text = "";

        try
        {
            await _gmail.SignInAsync(OpenInBrowser, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            _status.Text = "Sign-in was not finished.";
        }
        catch (Exception e)
        {
            _status.Text = e.Message;
        }
        finally
        {
            _signingIn = null;
        }
        Show();
        await LoadAsync();
    }

    // Shown until the file from Google Cloud is in place
    private Control SetupSteps()
    {
        var check = Ui.SmallButton("I added the file", () =>
        {
            _status.Text = _gmail.HasClient ? "" : "No client file in that folder yet.";
            Show();
        });

        var steps = new StackPanel { Spacing = 8 };
        steps.Children.Add(Wrapped("Google needs a one-time setup before an app may read your mail.", Ui.Text));
        steps.Children.Add(Wrapped("1. Open console.cloud.google.com, signed in as your Gmail, and create a project.", Ui.Muted));
        steps.Children.Add(Wrapped("2. APIs & Services → Library → Gmail API → Enable.", Ui.Muted));
        steps.Children.Add(Wrapped("3. Google Auth Platform → Get started. Give it a name and your email, audience: External.", Ui.Muted));
        steps.Children.Add(Wrapped("4. Audience → Publish app, so you don't have to sign in again every week.", Ui.Muted));
        steps.Children.Add(Wrapped("5. Clients → Create client → Desktop app, then download the JSON.", Ui.Muted));
        steps.Children.Add(Wrapped("6. Put that file in this folder:", Ui.Muted));
        steps.Children.Add(new SelectableTextBlock
        {
            Text = _gmail.Folder,
            FontSize = 12,
            Foreground = Ui.Accent,
            TextWrapping = TextWrapping.Wrap
        });
        steps.Children.Add(check);
        return Ui.Scrolling(steps);
    }

    private static TextBlock Wrapped(string text, IBrush color, bool centered = false)
    {
        var label = Ui.Label(text, 13, color);
        label.TextWrapping = TextWrapping.Wrap;
        if (centered) label.TextAlignment = TextAlignment.Center;
        return label;
    }

    private static Control Centered(Control content)
    {
        content.VerticalAlignment = VerticalAlignment.Center;
        content.HorizontalAlignment = HorizontalAlignment.Center;
        return content;
    }

    private void OpenInBrowser(string url)
    {
        try
        {
            var start = new ProcessStartInfo("xdg-open") { UseShellExecute = false };
            start.ArgumentList.Add(url);
            Process.Start(start);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            _status.Text = "Could not open the browser (xdg-open is missing).";
        }
    }
}
