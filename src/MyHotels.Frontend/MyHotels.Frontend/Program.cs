using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MyHotels.Frontend.Components;
using MyHotels.Frontend.Sessao;
using MyHotels.RCLAPI.Services;
using MyHotels.RCLAPI;
using MyHotels.RCLProdutos.Pages;
using MyHotels.RCLCompras.Pages;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Endereço da API (local ou Dev Tunnel), definido em appsettings.json.
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7280/";
builder.Services.AddMyHotelsFrontend(apiBaseUrl);

// ---------- Sessão do Cliente na Web: padrão BFF ----------
// Este projeto é um servidor: os componentes correm aqui e é ele que fala com a API.
// Os tokens ficam na memória (ArmazemSessoes); o browser só leva um cookie com o número da sessão.
builder.Services.AddSingleton<ArmazemSessoes>();
builder.Services.AddScoped<ISessaoArmazenamento, SessaoWebArmazenamento>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "MyHotels.Sessao";
        // HttpOnly: o JavaScript do browser não o consegue ler.
        options.Cookie.HttpOnly = true;
        // Secure: só viaja por HTTPS.
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        // Lax: não vai em pedidos feitos por outros sites (proteção CSRF), mas vai ao seguir um link.
        options.Cookie.SameSite = SameSiteMode.Lax;
        // Dura o mesmo que o refresh token (7 dias): depois disso a sessão já não se podia renovar.
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.LoginPath = "/conta/login";
        // Em cada pedido: o cookie é válido, mas a sessão ainda existe no cofre?
        options.Events.OnValidatePrincipal = ArmazemSessoes.ValidarCookieAsync;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Sair: um pedido HTTP normal (não é uma página), para a resposta poder apagar o cookie.
app.MapGet("/conta/sair", async (HttpContext http, ArmazemSessoes armazem, AutenticacaoApi autenticacao) =>
{
    // 1. Tira a sessão do cofre e avisa a API (o refresh token deixa de valer).
    var numero = http.User.FindFirst(ArmazemSessoes.ClaimSessao)?.Value;
    if (numero is not null && armazem.Remover(numero) is { } sessao)
    {
        await autenticacao.SairAsync(sessao.Tokens.RefreshToken);
    }

    // 2. Apaga o cookie e volta à página inicial.
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.LocalRedirect("~/");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(CatalogHome).Assembly, typeof(CartPage).Assembly);

app.Run();
