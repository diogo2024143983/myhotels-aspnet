using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MyHotels.Api.Autenticacao;
using MyHotels.Domain.Identity;
using MyHotels.Infrastructure.Data;
using MyHotels.Infrastructure.Identity;

namespace MyHotels.Api.Controllers;

/// <summary>
/// Contas e sessões do frontend (Identity + JWT).
/// <para>Login devolve dois tokens: um token de acesso JWT (RS256, 5 minutos) e um refresh token
/// (aleatório, 7 dias, de uso único). Quando o token de acesso expira, o frontend troca o refresh token
/// por um par novo em POST api/auth/refresh, sem pedir a password outra vez.</para>
/// <para>Os refresh tokens ficam na tabela AspNetUserTokens do Identity (sem migration nova), um por
/// utilizador e por aplicação (Web, MAUI), e só se guarda o resumo SHA-256:</para>
/// <code>
/// UserId | LoginProvider | Name                   | Value
/// a1b2…  | MyHotels.Api  | RefreshToken:Web       | 9F2C…E1  (resumo, nunca o token)
/// a1b2…  | MyHotels.Api  | RefreshTokenExpira:Web | 2027-01-03T18:00:00.0000000Z
/// </code>
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db,
    TokenService tokens,
    ChavesJwt chaves,
    IOptions<OpcoesJwt> opcoes,
    ILogger<AuthController> logger) : ControllerBase
{
    private const string Fornecedor = "MyHotels.Api";
    private const string PrefixoRefresh = "RefreshToken:";
    private static string NomeRefresh(string aplicacao) => PrefixoRefresh + aplicacao;
    private static string NomeExpira(string aplicacao) => "RefreshTokenExpira:" + aplicacao;

    /// <param name="Aplicacao">Web ou MAUI: cada aplicação tem o seu refresh token.</param>
    public sealed record LoginRequest([Required] string Email, [Required] string Password, string? Aplicacao = "Web");

    public sealed record RefreshRequest([Required] string RefreshToken);

    /// <summary>Dados pedidos no registo de um Cliente (ficam com estado Pendente).</summary>
    public sealed record RegisterClienteRequest(
        [Required, EmailAddress] string Email,
        [Required, MinLength(8)] string Password,
        [Required, StringLength(50)] string FirstName,
        [Required, StringLength(50)] string LastName,
        [RegularExpression(@"^\d{9}$", ErrorMessage = "O NIF deve ter 9 dígitos.")] string? Nif,
        [RegularExpression(@"^9\d{8}$", ErrorMessage = "O telemóvel deve ter 9 dígitos e começar por 9.")] string? Phone,
        [RegularExpression(@"^\d{4}-\d{3}$", ErrorMessage = "O código postal deve estar no formato 1234-567.")] string? PostalCode,
        [StringLength(200)] string? Address);

    public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, string RefreshToken, string Email, IEnumerable<string> Roles);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new { message = "Credenciais inválidas." });
        }

        if (await userManager.IsInRoleAsync(user, AppRoles.Cliente)
            && user.CustomerStatus != CustomerStatus.Active)
        {
            return Unauthorized(new { message = "Conta de cliente ainda pendente de ativação." });
        }

        var aplicacao = request.Aplicacao is "MAUI" ? "MAUI" : "Web";
        logger.LogInformation("Sessão iniciada: {Email} ({Aplicacao})", user.Email, aplicacao);
        return Ok(await EmitirAsync(user, aplicacao));
    }

    /// <summary>
    /// Troca um refresh token válido por um par novo (rotação: o refresh token recebido deixa de servir).
    /// É aqui que a API volta a consultar a base de dados: se a conta foi inativada ou os perfis mudaram,
    /// o token novo já reflete isso (ou não é emitido).
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest request)
    {
        var encontrado = await ProcurarAsync(request.RefreshToken);
        if (encontrado is null)
        {
            // Inventado, já usado (cada um só serve uma vez) ou a sessão já foi terminada.
            return SessaoTerminada();
        }

        var (user, aplicacao) = encontrado.Value;
        var expiraTexto = await userManager.GetAuthenticationTokenAsync(user, Fornecedor, NomeExpira(aplicacao));
        var valido = DateTime.TryParse(expiraTexto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var expiraEm)
                     && expiraEm > DateTime.UtcNow;
        var contaAtiva = user.IsActive
                         && (!await userManager.IsInRoleAsync(user, AppRoles.Cliente) || user.CustomerStatus == CustomerStatus.Active);
        if (!valido || !contaAtiva)
        {
            await ApagarRefreshAsync(user, aplicacao);
            return SessaoTerminada();
        }

        logger.LogInformation("Tokens renovados: {Email} ({Aplicacao})", user.Email, aplicacao);
        return Ok(await EmitirAsync(user, aplicacao));
    }

    /// <summary>
    /// Termina a sessão: apaga o refresh token, que deixa de poder renovar. O token de acesso que a
    /// aplicação tinha vale até expirar (um JWT não se revoga), mas a aplicação também o descarta.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest request)
    {
        if (await ProcurarAsync(request.RefreshToken) is { } encontrado)
        {
            await ApagarRefreshAsync(encontrado.Utilizador, encontrado.Aplicacao);
            logger.LogInformation("Sessão terminada: {Email} ({Aplicacao})", encontrado.Utilizador.Email, encontrado.Aplicacao);
        }

        return NoContent();
    }

    /// <summary>A chave pública (PEM) que verifica as assinaturas RS256. Pública por natureza.</summary>
    [HttpGet("chave-publica")]
    [AllowAnonymous]
    [Produces("text/plain")]
    public ContentResult ChavePublica() => Content(chaves.PublicaPem, "text/plain");

    [HttpPost("register-cliente")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> RegisterCliente([FromBody] RegisterClienteRequest request)
    {
        var existing = await userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
        {
            return Conflict(new { message = "Já existe um utilizador com este email." });
        }

        long? nif = long.TryParse(request.Nif, out var nifVal) ? nifVal : null;
        if (nif is not null
            && new ValidarNIF().GetValidationResult(nif, new ValidationContext(request)) is { } erroNif)
        {
            return BadRequest(new { message = erroNif.ErrorMessage });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            FirstName = request.FirstName,
            LastName = request.LastName,
            DisplayName = $"{request.FirstName} {request.LastName}".Trim(),
            Nif = nif,
            PhoneNumberCustom = request.Phone,
            PostalCode = request.PostalCode,
            Address = request.Address,
            IsActive = true,
            CustomerStatus = CustomerStatus.Pending
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Description)) });
        }

        await userManager.AddToRoleAsync(user, AppRoles.Cliente);
        return Ok(new { message = "Registo efetuado. Conta pendente de ativação pelo staff." });
    }

    /// <summary>Emite o par de tokens e guarda o resumo do refresh token (substituindo o anterior desta aplicação).</summary>
    private async Task<AuthResponse> EmitirAsync(ApplicationUser user, string aplicacao)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (tokenAcesso, expiraEm) = tokens.CriarTokenAcesso(user, roles);

        var refreshToken = tokens.CriarRefreshToken();
        await userManager.SetAuthenticationTokenAsync(user, Fornecedor, NomeRefresh(aplicacao), tokens.Resumo(refreshToken));
        await userManager.SetAuthenticationTokenAsync(user, Fornecedor, NomeExpira(aplicacao),
            DateTime.UtcNow.AddDays(opcoes.Value.DiasRefresh).ToString("O", CultureInfo.InvariantCulture));

        // O refresh token só sai daqui esta vez: na base de dados fica apenas o resumo.
        return new AuthResponse(tokenAcesso, expiraEm, refreshToken, user.Email ?? string.Empty, roles);
    }

    /// <summary>De quem é este refresh token, e de que aplicação? Procura-se pelo resumo.</summary>
    private async Task<(ApplicationUser Utilizador, string Aplicacao)?> ProcurarAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var resumo = tokens.Resumo(refreshToken);
        var linha = await db.UserTokens.AsNoTracking().FirstOrDefaultAsync(t =>
            t.LoginProvider == Fornecedor && t.Name.StartsWith(PrefixoRefresh) && t.Value == resumo);
        if (linha is null || await userManager.FindByIdAsync(linha.UserId) is not { } user)
        {
            return null;
        }

        return (user, linha.Name[PrefixoRefresh.Length..]);
    }

    private async Task ApagarRefreshAsync(ApplicationUser user, string aplicacao)
    {
        await userManager.RemoveAuthenticationTokenAsync(user, Fornecedor, NomeRefresh(aplicacao));
        await userManager.RemoveAuthenticationTokenAsync(user, Fornecedor, NomeExpira(aplicacao));
    }

    private UnauthorizedObjectResult SessaoTerminada() =>
        Unauthorized(new { message = "A sessão terminou. Inicie sessão novamente." });
}
