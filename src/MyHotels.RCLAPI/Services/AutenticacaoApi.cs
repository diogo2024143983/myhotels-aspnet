using System.Net.Http.Json;
using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// Os pedidos de api/auth que tratam da sessão: entrar, renovar e sair. Não levam token
/// (o refresh token vai no corpo do pedido).
/// </summary>
public sealed class AutenticacaoApi(HttpClient httpClient)
{
    public async Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/Auth/login", request, cancellationToken);
        return await ApiErros.LerAsync<AuthResponse>(response, "Login falhou. Verifique as credenciais.", cancellationToken);
    }

    /// <summary>Troca o refresh token por um par novo (o antigo deixa de servir).</summary>
    public async Task<ApiResult<AuthResponse>> RenovarAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/Auth/refresh", new RefreshRequest(refreshToken), cancellationToken);
        return await ApiErros.LerAsync<AuthResponse>(response, "A sessão terminou. Inicie sessão novamente.", cancellationToken);
    }

    /// <summary>Avisa a API de que a sessão terminou: o refresh token deixa de poder renovar.</summary>
    public async Task SairAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        try
        {
            await httpClient.PostAsJsonAsync("api/Auth/logout", new RefreshRequest(refreshToken), cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Sem rede: a sessão é apagada localmente na mesma; o refresh token expira sozinho.
        }
    }
}
