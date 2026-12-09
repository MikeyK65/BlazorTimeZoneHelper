using BlazorTimeZoneHelper.Components;
using BlazorTimeZoneHelper.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// Runs entirely in the browser (Blazor WebAssembly), so it can be hosted as static files.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped<LocalStorageService>();
builder.Services.AddScoped<TimeZoneService>();
// Open-Meteo allows calls straight from the browser, so no server is needed for the weather.
builder.Services.AddScoped(_ => new WeatherService(new HttpClient()));

await builder.Build().RunAsync();
