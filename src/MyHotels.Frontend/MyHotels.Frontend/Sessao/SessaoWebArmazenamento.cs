using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using MyHotels.RCLAPI.Services;

namespace MyHotels.Frontend.Sessao;

/// <summary>
/// A sessão na Web: os tokens estão no <see cref="ArmazemSessoes"/> (memória do servidor) e o número
/// da gaveta está no cookie, que o ASP.NET Core já transformou nas claims do utilizador.
/// Scoped: uma por ligação do browser (separador).
/// </summary>
public sealed class SessaoWebArmazenamento(
    AuthenticationStateProvider estadoAutenticacao,
    ArmazemSessoes armazem,
    NavigationManager navegacao) : ISessaoArmazenamento
{
    private async Task<string?> NumeroAsync()
    {
        var estado = await estadoAutenticacao.GetAuthenticationStateAsync();
        return estado.User.FindFirst(ArmazemSessoes.ClaimSessao)?.Value;
    }

    public async Task<SessaoGuardada?> LerAsync() => await NumeroAsync() is { } numero ? armazem.Obter(numero) : null;

    // Na renovação os tokens novos são escritos no próprio objeto que está no cofre: nada a fazer.
    public Task GuardarAsync(SessaoGuardada sessao) => Task.CompletedTask;

    public async Task ApagarAsync()
    {
        if (await NumeroAsync() is { } numero)
        {
            armazem.Remover(numero);
        }
    }

    // O cookie só se apaga na resposta a um pedido HTTP; um clique numa página interativa viaja pelo
    // SignalR, sem resposta HTTP. Por isso sai-se com um pedido normal ao endpoint /conta/sair.
    public Task SairAsync()
    {
        navegacao.NavigateTo("conta/sair", forceLoad: true);
        return Task.CompletedTask;
    }
}
