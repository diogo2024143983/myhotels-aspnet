using MyHotels.Frontend.Components;
using MyHotels.Shared;
using MyHotels.Shared.Pages;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Endereço da API (local ou Dev Tunnel), definido em appsettings.json.
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7280/";
builder.Services.AddMyHotelsFrontend(apiBaseUrl);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(CatalogHome).Assembly);

app.Run();
