using BudgetApp.Shared;
using BudgetApp.Shared.Services;
using BudgetApp.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IPayItemRepository, LocalStoragePayItemRepository>();
builder.Services.AddScoped<ISnapshotRepository, LocalStorageSnapshotRepository>();
builder.Services.AddScoped<ISettingsService, LocalStorageSettingsService>();
builder.Services.AddScoped<PayItemService>();

await builder.Build().RunAsync();
