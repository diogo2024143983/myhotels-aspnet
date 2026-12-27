using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// Uma sessão guardada: os tokens e um "trinco" para as renovações. O trinco existe porque podem
/// falhar vários pedidos ao mesmo tempo; sem ele, todos tentavam renovar com o mesmo refresh token,
/// mas cada refresh token só serve uma vez. Assim só um renova e os outros usam o token novo.
/// </summary>
public sealed class SessaoGuardada(AuthResponse tokens)
{
    public AuthResponse Tokens { get; set; } = tokens;
    public SemaphoreSlim Trinco { get; } = new(1, 1);
}

/// <summary>
/// Onde cada anfitrião guarda a sessão do Cliente. A lógica (renovar, terminar) é comum e está
/// na <see cref="SessaoCliente"/>; só muda o sítio:
/// <list type="bullet">
/// <item>Web (MyHotels.Frontend), padrão BFF: os tokens ficam na memória do servidor do frontend e
/// o browser só recebe um cookie HttpOnly com o número da sessão. O JavaScript nunca vê os tokens.</item>
/// <item>MAUI: os tokens ficam no SecureStorage do sistema operativo (Keystore no Android,
/// Keychain no iOS/macOS, DPAPI no Windows). O localStorage do BlazorWebView não é seguro para isto.</item>
/// </list>
/// </summary>
public interface ISessaoArmazenamento
{
    /// <summary>A sessão atual, ou null se ninguém entrou.</summary>
    Task<SessaoGuardada?> LerAsync();

    /// <summary>Guarda a sessão (depois do login no MAUI, ou de uma renovação).</summary>
    Task GuardarAsync(SessaoGuardada sessao);

    /// <summary>A sessão acabou (renovação recusada): apaga-a deste dispositivo.</summary>
    Task ApagarAsync();

    /// <summary>O Cliente carregou em Sair.</summary>
    Task SairAsync();
}
