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

    var payload = status.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
    if (string.IsNullOrWhiteSpace(payload))
        throw new InvalidOperationException("rgrv_status returned an empty payload.");
    using var json = JsonDocument.Parse(payload);
    var root = json.RootElement;
    var count = root.TryGetProperty("deviceCount", out var countValue) ? countValue.GetInt32() : -1;
    var adbFound = root.TryGetProperty("adbExecutableFound", out var adbValue) && adbValue.GetBoolean();

    Console.WriteLine("MCP handshake: PASS");
    Console.WriteLine("Tool discovery: PASS (" + string.Join(", ", names) + ")");
    Console.WriteLine("rgrv_status call: PASS");
    Console.WriteLine("ADB executable found: " + (adbFound ? "yes" : "no"));
    Console.WriteLine("ADB-visible device count: " + (count >= 0 ? count.ToString() : "unknown"));
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("Assistant Bridge test failed: " + ex.Message);
    return 1;
}
