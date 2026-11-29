using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

if (args.Length != 1 || !File.Exists(args[0]))
{
    Console.Error.WriteLine("Usage: smoke-test <path-to-RGRV101DC.AssistantBridge.dll>");
    return 2;
}

var transport = new StdioClientTransport(new StdioClientTransportOptions
{
    Name = "RGRV101DC Assistant Bridge smoke test",
    Command = "dotnet",
    Arguments = [Path.GetFullPath(args[0])]
});
var client = await McpClient.CreateAsync(transport);
var tools = await client.ListToolsAsync();
var names = tools.Select(t => t.Name).OrderBy(n => n).ToArray();
var expected = new[] { "diagnostics_collect", "glasses_snapshot", "rgrv_status" };
foreach (var name in expected)
{
    if (!names.Contains(name, StringComparer.Ordinal))
        throw new InvalidOperationException("Missing MCP tool: " + name);
}

var status = await client.CallToolAsync("rgrv_status", new Dictionary<string, object?>());
if (status.IsError == true)
    throw new InvalidOperationException("rgrv_status returned an MCP error.");

var text = status.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
if (string.IsNullOrWhiteSpace(text) || !text.Contains("RGRV101DC Assistant Bridge", StringComparison.Ordinal))
    throw new InvalidOperationException("rgrv_status returned an unexpected payload.");

Console.WriteLine("MCP handshake: PASS");
Console.WriteLine("Discovered tools: " + string.Join(", ", names));
Console.WriteLine("Read-only status tool call: PASS");
return 0;
