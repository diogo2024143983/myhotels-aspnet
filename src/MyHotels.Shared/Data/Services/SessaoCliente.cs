using System.Text;
using System.Text.Json;

namespace MyHotels.Shared.Data.Services;

/// <summary>
/// Sessão do cliente no frontend. O JWT fica guardado no dispositivo (localStorage, via
/// <see cref="ITokenStore"/>) e em memória neste serviço (scoped ao circuito/aplicação),
/// de onde o <see cref="BookingApiService"/> o lê para o cabeçalho Authorization.
/// </summary>
public sealed class SessaoCliente(ITokenStore tokenStore)
{
    private bool _carregada;

    public string? Token { get; private set; }
    public string? Email { get; private set; }
    public bool Autenticado => Token is not null;
    public event Action? Changed;

    /// <summary>
    /// Lê o token guardado no dispositivo (uma vez). Usa JS interop, por isso no Blazor Web
    /// deve ser chamado em OnAfterRenderAsync.
    /// </summary>
    public async Task<bool> CarregarAsync()
    {
        if (_carregada)
        {
            return Autenticado;
        }

        var token = await tokenStore.GetAsync();
        _carregada = true;
        if (token is not null && LerEmailValido(token) is null)
        {
            await tokenStore.ClearAsync(); // expirado ou inválido
            token = null;
        }

        Definir(token);
        return Autenticado;
    }

    public async Task IniciarAsync(string token)
    {
        await tokenStore.SetAsync(token);
        _carregada = true;
        Definir(token);
    }

    public async Task TerminarAsync()
    {
        await tokenStore.ClearAsync();
        _carregada = true;
        Definir(null);
    }

    private void Definir(string? token)
    {
        Token = token;
        Email = token is null ? null : LerEmailValido(token);
        Changed?.Invoke();
    }

    /// <summary>Devolve o email do token se este ainda não tiver expirado; senão null.</summary>
    private static string? LerEmailValido(string token)
    {
        var partes = token.Split('.');
        if (partes.Length != 3)
        {
            return null;
        }

        try
        {
            var payload = partes[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            var root = json.RootElement;

            if (root.TryGetProperty("exp", out var exp)
                && DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()) <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            return root.TryGetProperty("email", out var email) ? email.GetString() ?? "cliente" : "cliente";
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }
}
