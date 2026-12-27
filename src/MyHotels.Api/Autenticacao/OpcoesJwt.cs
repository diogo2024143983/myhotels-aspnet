namespace MyHotels.Api.Autenticacao;

/// <summary>
/// A secção "Jwt" do appsettings.json, lida para um objeto. Mudar a validade dos tokens é mudar
/// o appsettings.json, sem mexer no C#.
/// </summary>
public sealed class OpcoesJwt
{
    /// <summary>Quem emite o token (claim "iss"). A API só aceita tokens com este emissor.</summary>
    public string Emissor { get; set; } = "MyHotels.Api";

    /// <summary>Para quem é o token (claim "aud"): o frontend MyHotels (Web e MAUI).</summary>
    public string Audiencia { get; set; } = "MyHotels.Frontend";

    /// <summary>
    /// Minutos de validade do token de acesso. É curto de propósito: um JWT emitido não se pode
    /// revogar, por isso, se for roubado, só serve durante estes minutos.
    /// </summary>
    public int MinutosAcesso { get; set; } = 5;

    /// <summary>Dias de validade do refresh token (o que pede tokens de acesso novos sem password).</summary>
    public int DiasRefresh { get; set; } = 7;

    /// <summary>
    /// Tolerância a relógios desacertados ao verificar a expiração (ClockSkew).
    /// Por omissão o .NET usa 5 minutos, o que duplicaria a validade de um token de 5 minutos.
    /// </summary>
    public int SegundosTolerancia { get; set; } = 30;

    /// <summary>Pasta (dentro do projeto da API) onde ficam as chaves RSA em ficheiros .pem.</summary>
    public string PastaChaves { get; set; } = "Chaves";
}
