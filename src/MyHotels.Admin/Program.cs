using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using MyHotels.Admin;
using MyHotels.Admin.Components;
using MyHotels.Domain.Identity;
using MyHotels.Infrastructure;
using MyHotels.Infrastructure.Data;
using MyHotels.Infrastructure.Identity;
using MyHotels.Admin.Interfaces;
using MyHotels.Admin.Services;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMensagensService, MensagensService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();
builder.Services.AddMyHotelsData(builder.Configuration);
builder.Services.AddMyHotelsIdentityCore();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Staff", policy =>
        policy.RequireRole(AppRoles.Administrador, AppRoles.Funcionario));
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole(AppRoles.Administrador));
});

builder.Services.AddSingleton<IImagensService, ImagensServices>();
var app = builder.Build();

await Inicializacao.InicializarAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

// Terminar sessão: endpoint POST (o formulário do MainLayout envia o token antiforgery).
app.MapPost("/Account/Logout", async (SignInManager<ApplicationUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.LocalRedirect("/Account/Login");
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
