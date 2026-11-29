using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();
await builder.Build().RunAsync();

[McpServerToolType]
public static class RgrvReadOnlyTools
{
    private sealed record DeviceInfo(string Serial, string State, string Model, string Product);
    private static readonly string AdbPath = FindAdb();

    [McpServerTool(Name = "rgrv_status")]
    [Description("Read-only status of the local RGRV101DC bridge host and currently visible authorized ADB devices. Does not change device state.")]
    public static async Task<string> GetStatus(CancellationToken cancellationToken = default)
    {
        var version = await Run(AdbPath, ["version"], cancellationToken);
        var devices = await Run(AdbPath, ["devices", "-l"], cancellationToken);
        var parsed = ParseDevices(devices.Output);
        return JsonSerializer.Serialize(new
        {
            application = "RGRV101DC Assistant Bridge",
            mode = "read_only_phase_1",
            adbExecutableFound = File.Exists(AdbPath),
            adbVersion = version.Output,
            adbExitCode = version.ExitCode,
            deviceQueryExitCode = devices.ExitCode,
            devices = parsed,
            deviceCount = parsed.Count,
            note = devices.ExitCode == 0
                ? "Only devices currently reported by ADB are listed. This does not prove Hi Rokid cloud pairing or account authorization."
                : "ADB query failed; device inventory is unknown, not empty."
        }, JsonOptions);
    }

    [McpServerTool(Name = "glasses_snapshot")]
    [Description("Read a limited, read-only snapshot from one explicitly selected, currently authorized ADB glasses endpoint. Supply the exact serial from rgrv_status.")]
    public static async Task<string> GetGlassesSnapshot(
        [Description("Exact ADB serial shown by rgrv_status, such as host:port or the adb-tls mDNS serial.")] string serial,
        CancellationToken cancellationToken = default)
    {
        if (!IsSafeSerial(serial))
            return Error("invalid_serial", "Serial is empty or contains unsupported characters.");
        var devices = await Run(AdbPath, ["devices", "-l"], cancellationToken);
        if (devices.ExitCode != 0)
            return Error("adb_unavailable", "Could not verify the current ADB device list; no device command was issued.");
        var selected = ParseDevices(devices.Output).FirstOrDefault(d =>
            string.Equals(d.Serial, serial, StringComparison.Ordinal));
        if (selected is null || !string.Equals(selected.State, "device", StringComparison.Ordinal))
            return Error("device_not_authorized", "The exact serial is not currently reported by ADB as an authorized device.");

        var model = await Adb(serial, ["shell", "getprop", "ro.product.model"], cancellationToken);
        var android = await Adb(serial, ["shell", "getprop", "ro.build.version.release"], cancellationToken);
        var fingerprint = await Adb(serial, ["shell", "getprop", "ro.build.fingerprint"], cancellationToken);
        var battery = await Adb(serial, ["shell", "dumpsys", "battery"], cancellationToken);
        var wifi = await Adb(serial, ["shell", "dumpsys", "wifi"], cancellationToken);
        var bluetooth = await Adb(serial, ["shell", "settings", "get", "global", "bluetooth_on"], cancellationToken);

        var level = Regex.Match(battery.Output, @"(?im)^\s*level:\s*(\d+)").Groups[1].Value;
        var wifiState = Regex.Match(wifi.Output, @"Wi-Fi is (enabled|disabled)", RegexOptions.IgnoreCase).Groups[1].Value;
        return JsonSerializer.Serialize(new
        {
            serial,
            adbState = selected.State,
            model = Clean(model.Output),
            androidVersion = Clean(android.Output),
            buildFingerprint = Clean(fingerprint.Output),
            batteryLevelPercent = level,
            batteryExitCode = battery.ExitCode,
            wifiState = string.IsNullOrWhiteSpace(wifiState) ? "unknown" : wifiState.ToLowerInvariant(),
            wifiExitCode = wifi.ExitCode,
            bluetoothSetting = Clean(bluetooth.Output),
            bluetoothExitCode = bluetooth.ExitCode,
            evidence = "ADB/Android values only; not Hi Rokid account, cloud pairing, or companion CXR-L session state."
        }, JsonOptions);
    }

    [McpServerTool(Name = "diagnostics_collect")]
    [Description("Collect a bounded, read-only diagnostic snapshot for an explicitly selected authorized glasses endpoint. No shell arguments are accepted from the caller.")]
    public static Task<string> CollectDiagnostics(
        [Description("Exact ADB serial shown by rgrv_status.")] string serial,
        CancellationToken cancellationToken = default)
        => GetGlassesSnapshot(serial, cancellationToken);

    private static async Task<(int ExitCode, string Output)> Adb(
        string serial, string[] arguments, CancellationToken cancellationToken)
    {
        var args = new List<string> { "-s", serial };
        args.AddRange(arguments);
        return await Run(AdbPath, args, cancellationToken);
    }

    private static async Task<(int ExitCode, string Output)> Run(
        string executable, IEnumerable<string> arguments, CancellationToken cancellationToken)
    {
        if (!File.Exists(executable))
            return (-1, "ADB executable not found: " + executable);
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            await process.WaitForExitAsync(timeout.Token);
            var output = (await stdout) + Environment.NewLine + (await stderr);
            return (process.ExitCode, output.Trim());
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(true); } catch { }
            return (-2, "ADB command cancelled or timed out after 20 seconds.");
        }
        catch (Exception ex)
        {
            return (-3, ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static List<DeviceInfo> ParseDevices(string output)
    {
        var result = new List<DeviceInfo>();
        foreach (var line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("*", StringComparison.Ordinal) ||
                trimmed.StartsWith("adb server", StringComparison.OrdinalIgnoreCase))
                continue;
            var parts = Regex.Split(trimmed, @"\s+");
            if (parts.Length < 2 || !IsSafeSerial(parts[0])) continue;
            var model = Regex.Match(trimmed, @"(?:^|\s)model:(\S+)").Groups[1].Value;
            var product = Regex.Match(trimmed, @"(?:^|\s)product:(\S+)").Groups[1].Value;
            result.Add(new DeviceInfo(parts[0], parts[1], model, product));
        }
        return result;
    }

    private static bool IsSafeSerial(string? serial)
        => !string.IsNullOrWhiteSpace(serial) && serial.Length <= 256 &&
           Regex.IsMatch(serial, @"^[A-Za-z0-9._:\-]+$");

    private static string Clean(string value)
        => string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();

    private static string FindAdb()
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe"),
            Path.Combine(AppContext.BaseDirectory, "..", "platform-tools", "adb.exe"),
            @"C:\platform-tools\adb.exe"
        };
        return candidates.Select(Path.GetFullPath).FirstOrDefault(File.Exists)
            ?? Path.GetFullPath(candidates[0]);
    }

    private static string Error(string code, string message)
        => JsonSerializer.Serialize(new { ok = false, error = code, message }, JsonOptions);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
}
