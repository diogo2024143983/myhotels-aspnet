using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MyHotels.RCLAPI.DTO;
using MyHotels.RCLAPI.Services;

namespace MyHotels.Frontend.Sessao;

/// <summary>
/// O "cofre" das sessões, na memória do servidor do frontend Web (padrão BFF: Backend For Frontend).
/// Quem entra fica com uma gaveta: o número da gaveta vai num cookie HttpOnly e os tokens ficam aqui.
/// O browser nunca recebe os tokens, por isso um script malicioso na página não os consegue roubar.
/// Singleton: um só cofre para o servidor inteiro. Limitação assumida: é memória; reiniciar o
/// frontend esvazia o cofre e os clientes voltam a entrar (em produção usar-se-ia Redis ou a BD).
/// </summary>
public sealed class ArmazemSessoes
{
    /// <summary>Nome da claim do cookie que guarda o número da gaveta.</summary>
    public const string ClaimSessao = "sessao";

    private readonly ConcurrentDictionary<string, SessaoGuardada> _sessoes = new();

    /// <summary>Guarda os tokens numa gaveta nova e devolve o número (32 bytes aleatórios).</summary>
    public string Criar(AuthResponse tokens)
    {
        var numero = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessoes[numero] = new SessaoGuardada(tokens);
        return numero;
    }

    public SessaoGuardada? Obter(string numero) => _sessoes.TryGetValue(numero, out var sessao) ? sessao : null;

    public SessaoGuardada? Remover(string numero) => _sessoes.TryRemove(numero, out var sessao) ? sessao : null;

    /// <summary>O utilizador do cookie: email, perfis e o número da gaveta (não leva tokens).</summary>
    public static ClaimsPrincipal Utilizador(AuthResponse tokens, string numero)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, tokens.Email),
            new(ClaimTypes.Email, tokens.Email),
            new(ClaimSessao, numero)
        };
        claims.AddRange(tokens.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>
    /// Em cada pedido HTTP com cookie: o cookie pode ser válido e a gaveta já não existir (o frontend
    /// reiniciou ou a renovação foi recusada). Nesse caso o cookie é rejeitado e apagado.
    /// </summary>
    public static async Task ValidarCookieAsync(CookieValidatePrincipalContext contexto)
    {
        var numero = contexto.Principal?.FindFirst(ClaimSessao)?.Value;
        var armazem = contexto.HttpContext.RequestServices.GetRequiredService<ArmazemSessoes>();
        if (numero is null || armazem.Obter(numero) is null)
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
