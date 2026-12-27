using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MyHotels.Infrastructure.Identity;

namespace MyHotels.Api.Autenticacao;

/// <summary>
/// Cria os tokens. É o único sítio onde se usa a chave privada.
/// </summary>
public sealed class TokenService(ChavesJwt chaves, IOptions<OpcoesJwt> opcoes)
{
    private readonly OpcoesJwt _jwt = opcoes.Value;

    /// <summary>
    /// Token de acesso: um JWT com as claims do utilizador, assinado com RS256 (RSA + SHA-256).
    /// As claims ficam visíveis a quem ler o token (está assinado, não cifrado): nunca levam segredos.
    /// </summary>
    public (string Token, DateTime ExpiraEm) CriarTokenAcesso(ApplicationUser utilizador, IList<string> roles)
    {
        var agora = DateTime.UtcNow;
        var expiraEm = agora.AddMinutes(_jwt.MinutosAcesso);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, utilizador.Id),
            new(JwtRegisteredClaimNames.Email, utilizador.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, utilizador.Id),
            new(ClaimTypes.Name, utilizador.UserName ?? utilizador.Email ?? utilizador.Id)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var descricao = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Emissor,
            Audience = _jwt.Audiencia,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = agora,
            NotBefore = agora,
            Expires = expiraEm,
            // Cabeçalho do token: { "alg": "RS256", "kid": "...", "typ": "JWT" }.
            SigningCredentials = new SigningCredentials(chaves.Privada, SecurityAlgorithms.RsaSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descricao), expiraEm);
    }

    /// <summary>Refresh token: 64 bytes aleatórios (gerador criptográfico), em Base64Url. Não é um JWT.</summary>
    public string CriarRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));

    /// <summary>
    /// Resumo SHA-256 do refresh token. É o resumo que se guarda na base de dados, tal como se faz
    /// com as passwords: quem copiar a tabela não fica com refresh tokens utilizáveis.
    /// </summary>
    public string Resumo(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
