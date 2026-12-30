using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ProgressApp.Core;

public record Mail(string Id, string From, string Subject, string Preview, DateTime Received, bool Unread);

// Google no longer accepts the saved sign-in, so you have to sign in again
public class SignedOutException : Exception
{
    public SignedOutException(string message) : base(message) { }
}

// Signs in on Google's own page and reads the inbox. It can only read, never send or delete.
public class Gmail
{
    private const string Scope = "https://www.googleapis.com/auth/gmail.readonly";
    private const string Api = "https://gmail.googleapis.com/gmail/v1/users/me";

    private readonly HttpClient _http;
    private readonly string _folder;
    private string? _access;
    private DateTime _accessUntil;

    public string Address { get; }
    public string Folder => _folder;

    public Gmail(string dataFolder, string address, HttpMessageHandler? handler = null)
    {
        Address = address;
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.Timeout = TimeSpan.FromSeconds(20);

        // Secrets get their own folder, which git is told to never upload
        _folder = Path.Combine(dataFolder, "google");
        Directory.CreateDirectory(_folder);
        var ignore = Path.Combine(_folder, ".gitignore");
        if (!File.Exists(ignore)) File.WriteAllText(ignore, "*\n");
    }

    private string TokenFile => Path.Combine(_folder, "token.json");

    // The file downloaded from Google Cloud, under its original name or as client.json
    private string? ClientFile =>
        Directory.EnumerateFiles(_folder, "client*.json").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();

    public bool HasClient => ClientFile is not null;
    public bool IsSignedIn => File.Exists(TokenFile);

    private (string Id, string Secret) Client()
    {
        var file = ClientFile ?? throw new InvalidOperationException("The Google client file is missing.");
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        if (!json.RootElement.TryGetProperty("installed", out var app))
            throw new InvalidOperationException("That client file is not for a \"Desktop app\". Make a new one of that type.");
        return (app.GetProperty("client_id").GetString()!, app.GetProperty("client_secret").GetString()!);
    }

    public async Task SignInAsync(Action<string> openBrowser, CancellationToken cancel)
    {
        var client = Client();
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var state = Base64Url(RandomNumberGenerator.GetBytes(24));

        // Google sends the browser back to this address, which only this computer can reach
        var redirect = $"http://127.0.0.1:{FreePort()}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(redirect);
        listener.Start();

        openBrowser("https://accounts.google.com/o/oauth2/v2/auth" +
                    $"?client_id={Uri.EscapeDataString(client.Id)}" +
                    $"&redirect_uri={Uri.EscapeDataString(redirect)}" +
                    "&response_type=code" +
                    $"&scope={Uri.EscapeDataString(Scope)}" +
                    $"&code_challenge={challenge}&code_challenge_method=S256" +
                    $"&state={state}" +
                    "&access_type=offline&prompt=consent" +
                    $"&login_hint={Uri.EscapeDataString(Address)}");

        string? code = null;
        await using (cancel.Register(listener.Stop))
        {
            while (code is null)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception) when (cancel.IsCancellationRequested)
                {
                    throw new OperationCanceledException(cancel);
                }

                var query = context.Request.QueryString;
                if (query["state"] != state)
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    continue;
                }

                var page = Encoding.UTF8.GetBytes("<meta charset=\"utf-8\"><body style=\"background:#000;color:#fff;font-family:sans-serif\">" +
                                                  "Done. You can close this tab and go back to the app.</body>");
                context.Response.ContentType = "text/html";
                await context.Response.OutputStream.WriteAsync(page, cancel);
                context.Response.Close();

                if (query["error"] is { } error)
                    throw new InvalidOperationException($"Google did not allow the sign-in ({error}).");
                code = query["code"];
            }
        }

        using var tokens = await TokenAsync(new()
        {
            ["client_id"] = client.Id,
            ["client_secret"] = client.Secret,
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = redirect
        }, cancel);

        var root = tokens.RootElement;
        if (root.TryGetProperty("scope", out var granted) && !granted.GetString()!.Split(' ').Contains(Scope))
            throw new InvalidOperationException("The box for reading your mail was not ticked. Sign in again and tick it.");
        Remember(root);

        // Make sure it is the account this app is meant for
        using var profile = await GetAsync($"{Api}/profile", cancel);
        var signedIn = profile.RootElement.GetProperty("emailAddress").GetString();
        if (!string.Equals(signedIn, Address, StringComparison.OrdinalIgnoreCase))
        {
            _access = null;
            throw new InvalidOperationException($"You signed in as {signedIn}. Sign in as {Address} instead.");
        }

        WritePrivate(TokenFile, JsonSerializer.Serialize(new { refresh_token = root.GetProperty("refresh_token").GetString() }));
    }

    public async Task<List<Mail>> InboxAsync(int count = 30, CancellationToken cancel = default)
    {
        using var list = await GetAsync($"{Api}/messages?labelIds=INBOX&maxResults={count}", cancel);
        if (!list.RootElement.TryGetProperty("messages", out var messages)) return new List<Mail>();

        // A few at a time, so Google does not refuse us
        using var gate = new SemaphoreSlim(5);
        var reads = messages.EnumerateArray().Select(async message =>
        {
            await gate.WaitAsync(cancel);
            try { return await ReadAsync(message.GetProperty("id").GetString()!, cancel); }
            finally { gate.Release(); }
        }).ToList();

        return (await Task.WhenAll(reads)).ToList();
    }

    private async Task<Mail> ReadAsync(string id, CancellationToken cancel)
    {
        using var json = await GetAsync($"{Api}/messages/{id}?format=metadata&metadataHeaders=From&metadataHeaders=Subject", cancel);
        var root = json.RootElement;

        string from = "", subject = "";
        if (root.TryGetProperty("payload", out var payload) && payload.TryGetProperty("headers", out var headers))
            foreach (var header in headers.EnumerateArray())
            {
                var name = header.GetProperty("name").GetString();
                var value = header.GetProperty("value").GetString() ?? "";
                if (string.Equals(name, "From", StringComparison.OrdinalIgnoreCase)) from = SenderName(value);
                if (string.Equals(name, "Subject", StringComparison.OrdinalIgnoreCase)) subject = value;
            }

        var preview = root.TryGetProperty("snippet", out var snippet) ? WebUtility.HtmlDecode(snippet.GetString() ?? "") : "";
        var received = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(root.GetProperty("internalDate").GetString()!));
        var unread = root.TryGetProperty("labelIds", out var labels) &&
                     labels.EnumerateArray().Any(label => label.GetString() == "UNREAD");

        return new Mail(id, from, subject.Length > 0 ? subject : "(no subject)", preview, received.LocalDateTime, unread);
    }

    // "Maria P <maria@x.org>" becomes "Maria P"
    private static string SenderName(string from)
    {
        var bracket = from.LastIndexOf('<');
        if (bracket < 0) return from.Trim();
        var name = from[..bracket].Trim().Trim('"');
        return name.Length > 0 ? name : from[(bracket + 1)..].TrimEnd('>', ' ');
    }

    private async Task<JsonDocument> GetAsync(string url, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await AccessAsync(cancel));
        using var response = await _http.SendAsync(request, cancel);
        var body = await response.Content.ReadAsStringAsync(cancel);
        if (response.IsSuccessStatusCode) return JsonDocument.Parse(body);

        if (response.StatusCode == HttpStatusCode.Unauthorized) _access = null;
        throw new HttpRequestException($"Gmail answered {(int)response.StatusCode}: {ErrorText(body)}");
    }

    // The short-lived key for Gmail, renewed with the saved sign-in when it runs out
    private readonly SemaphoreSlim _renew = new(1);

    private async Task<string> AccessAsync(CancellationToken cancel)
    {
        await _renew.WaitAsync(cancel);
        try
        {
            if (_access is not null && DateTime.UtcNow < _accessUntil) return _access;
            if (!IsSignedIn) throw new SignedOutException("Sign in to see your inbox.");

            using var saved = JsonDocument.Parse(await File.ReadAllTextAsync(TokenFile, cancel));
            var client = Client();
            try
            {
                using var tokens = await TokenAsync(new()
                {
                    ["client_id"] = client.Id,
                    ["client_secret"] = client.Secret,
                    ["refresh_token"] = saved.RootElement.GetProperty("refresh_token").GetString()!,
                    ["grant_type"] = "refresh_token"
                }, cancel);
                Remember(tokens.RootElement);
            }
            catch (SignedOutException)
            {
                File.Delete(TokenFile);
                throw;
            }
            return _access!;
        }
        finally
        {
            _renew.Release();
        }
    }

    private void Remember(JsonElement tokens)
    {
        _access = tokens.GetProperty("access_token").GetString();
        _accessUntil = DateTime.UtcNow.AddSeconds(tokens.GetProperty("expires_in").GetInt32() - 60);
    }

    private async Task<JsonDocument> TokenAsync(Dictionary<string, string> form, CancellationToken cancel)
    {
        using var response = await _http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(form), cancel);
        var body = await response.Content.ReadAsStringAsync(cancel);
        if (response.IsSuccessStatusCode) return JsonDocument.Parse(body);

        if (body.Contains("invalid_grant")) throw new SignedOutException("Your sign-in expired. Sign in again.");
        throw new HttpRequestException($"Google refused the sign-in: {ErrorText(body)}");
    }

    private static string ErrorText(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var error = json.RootElement.GetProperty("error");
            if (error.ValueKind == JsonValueKind.Object) return error.GetProperty("message").GetString()!;
            return json.RootElement.TryGetProperty("error_description", out var more) ? more.GetString()! : error.GetString()!;
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "no details";
        }
    }

    // Only your user can read the file
    private static void WritePrivate(string file, string text)
    {
        File.Delete(file);
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var writer = new StreamWriter(file, options);
        writer.Write(text);
    }

    private static int FreePort()
    {
        var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
