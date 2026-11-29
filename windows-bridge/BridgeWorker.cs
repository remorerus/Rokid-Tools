using System.Diagnostics;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Net.Sockets;

public sealed class BridgeWorker : BackgroundService
{
    private const string Dir = @"C:\ProgramData\RokidBridge";
    private readonly ILogger<BridgeWorker> log;
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private Cfg cfg = null!;
    private long lastId;
    public BridgeWorker(ILogger<BridgeWorker> logger) => log = logger;

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        cfg = Cfg.Load(Dir);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("RE-Vision-PC-Bridge/0.1");
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.Token);
        http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        var cursor = Path.Combine(Dir, "last-comment-id.txt");
        if (File.Exists(cursor) && long.TryParse(await File.ReadAllTextAsync(cursor, stop), out var saved)) lastId = saved;
        log.LogInformation("Bridge online; queue {Repo} issue #{Issue}", cfg.Repo, cfg.Issue);
        while (!stop.IsCancellationRequested)
        {
            try { await Poll(stop); }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Queue polling error"); }
            await Task.Delay(TimeSpan.FromSeconds(10), stop);
        }
    }

    private async Task Poll(CancellationToken ct)
    {
        var url = "https://api.github.com/repos/" + cfg.Repo + "/issues/" + cfg.Issue + "/comments?per_page=100";
        using var res = await http.GetAsync(url, ct);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            long id = c.GetProperty("id").GetInt64();
            if (id <= lastId) continue;
            lastId = id;
            await File.WriteAllTextAsync(Path.Combine(Dir, "last-comment-id.txt"), lastId.ToString(), ct);
            string author = c.GetProperty("user").GetProperty("login").GetString() ?? "";
            string body = c.GetProperty("body").GetString() ?? "";
            if (!author.Equals(cfg.Owner, StringComparison.OrdinalIgnoreCase)) continue;
            if (!body.TrimStart().StartsWith("/rv", StringComparison.OrdinalIgnoreCase)) continue;
            await Reply(await Command(body.Trim(), ct), ct);
        }
    }

    private async Task<string> Command(string cmd, CancellationToken ct)
    {
        if (cmd.Equals("/rv help", StringComparison.OrdinalIgnoreCase))
            return Help();
        if (cmd.Equals("/rv ping", StringComparison.OrdinalIgnoreCase))
            return "Bridge online. Commands are read-only; no inbound PC port is open.";
        if (cmd.Equals("/rv devices", StringComparison.OrdinalIgnoreCase))
            return await Adb(null, new[] { "devices", "-l" }, ct);
        if (cmd.Equals("/rv wifi", StringComparison.OrdinalIgnoreCase))
            return await OneDevice(new[] { "shell", "dumpsys", "wifi" }, ct);
        if (cmd.Equals("/rv accessibility", StringComparison.OrdinalIgnoreCase))
        {
            var a = await OneDevice(new[] { "shell", "settings", "get", "secure", "accessibility_enabled" }, ct);
            var s = await OneDevice(new[] { "shell", "settings", "get", "secure", "enabled_accessibility_services" }, ct);
            var d = await OneDevice(new[] { "shell", "dumpsys", "accessibility" }, ct);
            return "accessibility_enabled:\n" + a + "\nenabled_accessibility_services:\n" + s + "\ndumpsys:\n" + d;
        }
        if (cmd.Equals("/rv processes", StringComparison.OrdinalIgnoreCase))
            return await OneDevice(new[] { "shell", "dumpsys", "activity", "processes" }, ct);
        return "Unknown command. Allowed commands:\n" + Help();
    }

    private async Task<string> OneDevice(string[] args, CancellationToken ct)
    {
        var list = await Adb(null, new[] { "devices" }, ct);
        var ids = list.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1)
            .Select(x => x.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(x => x.Length > 1 && x[1] == "device").Select(x => x[0]).ToArray();
        if (ids.Length == 0) return "No connected ADB device.\n" + list;
        if (ids.Length > 1) return "More than one ADB device; disconnect extras.\n" + list;
        return await Adb(ids[0], args, ct);
    }

    private async Task<string> Adb(string? serial, string[] args, CancellationToken ct)
    {
        // Never start a second ADB server under LocalSystem: use the interactive user's server only.
        try
        {
            using var probe = new TcpClient();
            await probe.ConnectAsync("127.0.0.1", 5037, ct);
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException)
        {
            return "ADB server is not running on 127.0.0.1:5037. Start the existing ADB server in your Windows session first.";
        }
        var p = new ProcessStartInfo(cfg.Adb) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        if (serial != null) { p.ArgumentList.Add("-s"); p.ArgumentList.Add(serial); }
        foreach (var a in args) p.ArgumentList.Add(a);
        using var proc = Process.Start(p) ?? throw new InvalidOperationException("Cannot start adb.exe");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(25));
        var stdoutTask = proc.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderrTask = proc.StandardError.ReadToEndAsync(timeout.Token);
        await proc.WaitForExitAsync(timeout.Token);
        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        var output = stdout + (string.IsNullOrWhiteSpace(stderr) ? "" : "\nSTDERR:\n" + stderr);
        if (output.Length > 12000) output = output[..12000] + "\n...[truncated]";
        return "exit=" + proc.ExitCode + "\n" + output;
    }

    private async Task Reply(string result, CancellationToken ct)
    {
        var url = "https://api.github.com/repos/" + cfg.Repo + "/issues/" + cfg.Issue + "/comments";
        var body = "### RE:Vision PC Bridge result\n\n" + result;
        using var content = new StringContent(JsonSerializer.Serialize(new { body }), Encoding.UTF8, "application/json");
        using var res = await http.PostAsync(url, content, ct);
        res.EnsureSuccessStatusCode();
    }

    private static string Help() =>
        "/rv ping - bridge status\n/rv devices - ADB device list\n/rv wifi - Wi-Fi diagnostics\n/rv accessibility - accessibility diagnostics\n/rv processes - Android process snapshot\n/rv help - help\nAll commands are read-only; arbitrary shell is disabled.";
}

internal sealed record Cfg(string Repo, int Issue, string Owner, string Adb, string Token)
{
    public static Cfg Load(string dir)
    {
        using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "config.json")));
        var r = d.RootElement;
        var encrypted = File.ReadAllBytes(Path.Combine(dir, "token.dpapi"));
        var token = Encoding.UTF8.GetString(ProtectedData.Unprotect(encrypted, null, DataProtectionScope.LocalMachine));
        var cfg = new Cfg(r.GetProperty("repo").GetString()!, r.GetProperty("issueNumber").GetInt32(),
            r.GetProperty("ownerLogin").GetString()!, r.GetProperty("adbPath").GetString()!, token);
        if (!System.Text.RegularExpressions.Regex.IsMatch(cfg.Repo, @"^[\w.-]+/[\w.-]+$") ||
            cfg.Issue < 1 || string.IsNullOrWhiteSpace(cfg.Owner) || !File.Exists(cfg.Adb))
            throw new InvalidDataException("Invalid configuration");
        return cfg;
    }
}