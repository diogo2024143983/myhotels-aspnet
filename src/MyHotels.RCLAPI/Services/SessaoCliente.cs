using Microsoft.Extensions.Logging;
using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// A sessão do Cliente, vista pelas páginas e pelo <see cref="BookingApiService"/>.
/// O token de acesso (JWT RS256) dura poucos minutos; quando a API responde 401 a um pedido,
/// <see cref="RenovarAsync"/> troca o refresh token por um par novo e o pedido é repetido.
/// Onde os tokens ficam guardados depende do anfitrião (<see cref="ISessaoArmazenamento"/>).
/// </summary>
public sealed class SessaoCliente(ISessaoArmazenamento armazenamento, AutenticacaoApi autenticacao, ILogger<SessaoCliente> logger)
{
    private bool _carregada;

    public string? Email { get; private set; }
    public bool Autenticado => Email is not null;
    public event Action? Changed;

    /// <summary>Lê a sessão guardada (uma vez) e devolve se há Cliente com sessão iniciada.</summary>
    public async Task<bool> CarregarAsync()
    {
        if (!_carregada)
        {
            _carregada = true;
            Definir((await armazenamento.LerAsync())?.Tokens);
        }

        return Autenticado;
    }

    /// <summary>Guarda a sessão acabada de abrir (login interativo, no MAUI).</summary>
    public async Task IniciarAsync(AuthResponse tokens)
    {
        await armazenamento.GuardarAsync(new SessaoGuardada(tokens));
        _carregada = true;
        Definir(tokens);
    }

    /// <summary>O token de acesso atual, ou null se ninguém entrou.</summary>
    public async Task<string?> ObterTokenAsync() => (await armazenamento.LerAsync())?.Tokens.Token;

    /// <summary>
    /// A API recusou <paramref name="tokenQueFalhou"/> (401): pede um par novo com o refresh token.
    /// Devolve true se já há um token novo para repetir o pedido.
    /// </summary>
    public async Task<bool> RenovarAsync(string tokenQueFalhou)
    {
        var sessao = await armazenamento.LerAsync();
        if (sessao is null)
        {
            return false;
        }

        await sessao.Trinco.WaitAsync();
        try
        {
            // Enquanto esperava pelo trinco, outro pedido pode já ter renovado.
            if (sessao.Tokens.Token != tokenQueFalhou)
            {
                return true;
            }

            ApiResult<AuthResponse> resultado;
            try
            {
                resultado = await autenticacao.RenovarAsync(sessao.Tokens.RefreshToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                // Sem rede: não se apaga a sessão, o refresh token pode continuar válido.
                return false;
            }

            if (resultado.Ok && resultado.Value is not null)
            {
                sessao.Tokens = resultado.Value;
                await armazenamento.GuardarAsync(sessao);
                logger.LogInformation("Token renovado para {Email}; expira às {Hora:HH:mm:ss} (UTC).", sessao.Tokens.Email, sessao.Tokens.ExpiresAtUtc);
                return true;
            }

            // Refresh token recusado (expirado, já usado, conta inativada): a sessão acabou.
            logger.LogInformation("Renovação recusada: a sessão de {Email} terminou.", sessao.Tokens.Email);
            await armazenamento.ApagarAsync();
            Definir(null);
            return false;
        }
        finally
        {
            sessao.Trinco.Release();
        }
    }

    /// <summary>Termina a sessão (avisa a API e apaga os tokens; na Web passa pelo endpoint /conta/sair).</summary>
    public async Task TerminarAsync()
    {
        await armazenamento.SairAsync();
        _carregada = true;
        Definir(null);
    }

    private void Definir(AuthResponse? tokens)
    {
        Email = tokens?.Email;
        Changed?.Invoke();
    }
}
