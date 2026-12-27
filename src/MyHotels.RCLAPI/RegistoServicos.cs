using Microsoft.Extensions.DependencyInjection;
using MyHotels.RCLAPI.Interfaces;
using MyHotels.RCLAPI.Services;

namespace MyHotels.RCLAPI;

/// <summary>
/// Registo comum dos serviços do frontend: os dois hosts (Web e MAUI) chamam AddMyHotelsFrontend().
/// </summary>
public static class RegistoServicos
{
    /// <summary>Header que salta a página de aviso do Dev Tunnel (como na aplicação de referência das aulas); em localhost não faz nada.</summary>
    public const string DevTunnelHeader = "X-Tunnel-Skip-AntiPhishing-Page";

    public static IServiceCollection AddMyHotelsFrontend(this IServiceCollection services, string apiBaseUrl)
    {
        if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var api))
        {
            throw new ArgumentException("O endereço da API não é válido.", nameof(apiBaseUrl));
        }

        services.AddSingleton(new ImagensApi(api));
        services.AddScoped<CartState>();
        services.AddScoped<FavoritosState>();
        // A sessão do Cliente. Onde se guardam os tokens (ISessaoArmazenamento) regista-o cada anfitrião:
        // Web: memória do servidor + cookie HttpOnly (BFF); MAUI: SecureStorage.
        services.AddScoped<SessaoCliente>();

        services.AddHttpClient<ICatalogApi, CatalogApiService>(client =>
        {
            client.BaseAddress = api;
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Add(DevTunnelHeader, "true");
        });
        services.AddHttpClient<AutenticacaoApi>(client =>
        {
            client.BaseAddress = api;
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Add(DevTunnelHeader, "true");
        });
        services.AddHttpClient<BookingApiService>(client =>
        {
            client.BaseAddress = api;
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.Add(DevTunnelHeader, "true");
        });

        return services;
    }
}
