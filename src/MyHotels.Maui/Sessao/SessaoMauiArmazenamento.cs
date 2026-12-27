using System.Text.Json;
using Microsoft.AspNetCore.Components;
using MyHotels.RCLAPI.DTO;
using MyHotels.RCLAPI.Services;

namespace MyHotels.Maui.Sessao;

/// <summary>
/// A sessão no MAUI. Não há servidor do frontend nem cookies: a aplicação fala diretamente com a API
/// e guarda os tokens no SecureStorage do sistema operativo, que os cifra (Keystore no Android,
/// Keychain no iOS/macOS, DPAPI no Windows). O localStorage do BlazorWebView não serve para isto:
/// é texto simples, como num browser.
/// </summary>
public sealed class SessaoMauiArmazenamento(AutenticacaoApi autenticacao, NavigationManager navegacao) : ISessaoArmazenamento
{
    private const string Chave = "myhotels.sessao";

    // Em memória, para não ir ao SecureStorage em cada pedido.
    private SessaoGuardada? _atual;
    private bool _lida;

    public async Task<SessaoGuardada?> LerAsync()
    {
        // Só da primeira vez: a aplicação pode ter sido fechada com a sessão aberta.
        if (!_lida)
        {
            _lida = true;
            try
            {
                var json = await SecureStorage.Default.GetAsync(Chave);
                if (!string.IsNullOrEmpty(json) && JsonSerializer.Deserialize<AuthResponse>(json) is { } tokens)
                {
                    _atual = new SessaoGuardada(tokens);
                }
            }
            catch (Exception)
            {
                // SecureStorage indisponível ou dados estragados: começa sem sessão.
                _atual = null;
            }
        }

        return _atual;
    }

    public async Task GuardarAsync(SessaoGuardada sessao)
    {
        _atual = sessao;
        _lida = true;
        try
        {
            // O SecureStorage só guarda texto: os tokens vão em JSON.
            await SecureStorage.Default.SetAsync(Chave, JsonSerializer.Serialize(sessao.Tokens));
        }
        catch (Exception)
        {
            // Sem SecureStorage: a sessão fica só em memória (perde-se ao fechar a aplicação).
        }
    }

    public Task ApagarAsync()
    {
        SecureStorage.Default.Remove(Chave);
        _atual = null;
        _lida = true;
        return Task.CompletedTask;
    }

    // Sair: avisa a API (o refresh token deixa de valer), apaga os tokens e volta à página inicial.
    public async Task SairAsync()
    {
        if (await LerAsync() is { } sessao)
        {
            await autenticacao.SairAsync(sessao.Tokens.RefreshToken);
        }

        await ApagarAsync();
        navegacao.NavigateTo("");
    }
}
