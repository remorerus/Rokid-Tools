using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = "RE-Vision PC Bridge");
builder.Services.AddHostedService<BridgeWorker>();
await builder.Build().RunAsync();