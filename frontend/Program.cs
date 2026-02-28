using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using Havoc.Frontend;
using Havoc.Frontend.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Use the Backend URL for API calls. Update with your actual backend URL or config.
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5026") });

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped<LocalStorageService>();
builder.Services.AddScoped<ThemeService>();

await builder.Build().RunAsync();
