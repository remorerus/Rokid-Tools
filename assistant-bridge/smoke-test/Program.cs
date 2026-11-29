using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

var serverPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(AppContext.BaseDirectory, "RGRV101DC.AssistantBridge.exe");
if (!File.Exists(serverPath))
{
    Console.Error.WriteLine("Assistant Bridge executable not found: " + serverPath);
    return 2;
}

try
{
    var isDll = string.Equals(Path.GetExtension(serverPath), ".dll", StringComparison.OrdinalIgnoreCase);
    var transport = new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = "RGRV101DC Assistant Bridge smoke test",
        Command = isDll ? "dotnet" : serverPath,
        Arguments = isDll ? [serverPath] : []
    });
    var client = await McpClient.CreateAsync(transport);
    var tools = await client.ListToolsAsync();
    var names = tools.Select(t => t.Name).OrderBy(n => n).ToArray();
    var expected = new[] { "diagnostics_collect", "glasses_snapshot", "rgrv_status" };
    foreach (var name in expected)
        if (!names.Contains(name, StringComparer.Ordinal))
            throw new InvalidOperationException("Missing MCP tool: " + name);

    var status = await client.CallToolAsync("rgrv_status", new Dictionary<string, object?>());
    if (status.IsError == true)
        throw new InvalidOperationException("rgrv_status returned an MCP error.");

    var statusText = status.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
    if (string.IsNullOrWhiteSpace(statusText))
        throw new InvalidOperationException("rgrv_status returned an empty payload.");

    using var statusJson = JsonDocument.Parse(statusText);
    var root = statusJson.RootElement;
    var count = root.TryGetProperty("deviceCount", out var countValue) ? countValue.GetInt32() : -1;
    var adbFound = root.TryGetProperty("adbExecutableFound", out var adbValue) && adbValue.GetBoolean();

    Console.WriteLine("MCP handshake: PASS");
    Console.WriteLine("Tool discovery: PASS (" + string.Join(", ", names) + ")");
    Console.WriteLine("rgrv_status call: PASS");
    Console.WriteLine("ADB executable found: " + (adbFound ? "yes" : "no"));
    Console.WriteLine("ADB-visible device count: " + (count >= 0 ? count.ToString() : "unknown"));

    if (adbFound && root.TryGetProperty("devices", out var devices) && devices.ValueKind == JsonValueKind.Array)
    {
        var selected = devices.EnumerateArray().FirstOrDefault(d =>
            d.TryGetProperty("State", out var state) && state.GetString() == "device" &&
            d.TryGetProperty("Serial", out var serialValue) && !string.IsNullOrWhiteSpace(serialValue.GetString()));
        if (selected.ValueKind == JsonValueKind.Object)
        {
            var serial = selected.GetProperty("Serial").GetString()!;
            var snapshot = await client.CallToolAsync("glasses_snapshot",
                new Dictionary<string, object?> { ["serial"] = serial });
            if (snapshot.IsError == true)
                throw new InvalidOperationException("glasses_snapshot returned an MCP error.");
            var snapshotText = snapshot.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(snapshotText))
                throw new InvalidOperationException("glasses_snapshot returned an empty payload.");
            using var snapshotJson = JsonDocument.Parse(snapshotText);
            var data = snapshotJson.RootElement;
            if (data.TryGetProperty("error", out var error))
                throw new InvalidOperationException("glasses_snapshot failed: " + error.GetString());

            Console.WriteLine("Read-only glasses snapshot: PASS");
            Console.WriteLine("Model: " + ReadString(data, "model"));
            Console.WriteLine("Android: " + ReadString(data, "androidVersion"));
            Console.WriteLine("Battery: " + ReadString(data, "batteryLevelPercent") + "%");
            Console.WriteLine("Wi-Fi: " + ReadString(data, "wifiState"));
            Console.WriteLine("Bluetooth setting: " + ReadString(data, "bluetoothSetting"));
        }
        else
        {
            Console.WriteLine("Read-only glasses snapshot: SKIPPED (no authorized ADB device)");
        }
    }
    else
    {
        Console.WriteLine("Read-only glasses snapshot: SKIPPED (ADB executable unavailable or device list unknown)");
    }

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Assistant Bridge test failed: " + ex.Message);
    return 1;
}

static string ReadString(JsonElement element, string name)
    => element.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
        ? value.ToString()
        : "unknown";
