using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SmartX.Client;
using SmartX.Client.Services;
using SmartX.Application.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri("http://localhost:5250/") 
});
builder.Services.AddScoped<SmartXApiClient>();

// Scoped = one instance per browser session in Blazor WASM, so the Command Stream
// state (data, search text, filters, selected device) survives page navigation.
builder.Services.AddScoped<CommandStreamState>();

builder.Services.AddScoped<AlarmDashboardState>();
builder.Services.AddScoped<SensorRegistrationState>();
builder.Services.AddScoped<TopologyState>();

await builder.Build().RunAsync();
