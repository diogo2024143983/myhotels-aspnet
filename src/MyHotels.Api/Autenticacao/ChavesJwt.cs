using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace MyHotels.Api.Autenticacao;

/// <summary>
/// O par de chaves RSA usado para assinar os tokens com RS256.
/// <list type="bullet">
/// <item>A chave <b>privada</b> assina. Só a API a tem: quem a tivesse podia fabricar tokens válidos.
/// Fica na pasta Chaves, que tem um .gitignore próprio e nunca vai para o repositório.</item>
/// <item>A chave <b>pública</b> só verifica assinaturas. Pode ser divulgada
/// (GET /api/auth/chave-publica, jwt.io, outra API) sem permitir criar tokens.</item>
/// </list>
/// No primeiro arranque as chaves são geradas e gravadas; nos seguintes são lidas, para que os
/// tokens já emitidos continuem válidos depois de reiniciar a API. Registada como Singleton.
/// </summary>
public sealed class ChavesJwt
{
    public RsaSecurityKey Privada { get; }
    public RsaSecurityKey Publica { get; }

    /// <summary>A chave pública em formato PEM (texto).</summary>
    public string PublicaPem { get; }

    private ChavesJwt(RSA rsa)
    {
        PublicaPem = rsa.ExportSubjectPublicKeyInfoPem();

        // Um objeto RSA só com a parte pública: com ele não é possível assinar.
        var rsaPublica = RSA.Create();
        rsaPublica.ImportFromPem(PublicaPem);

        // "kid" (key id): vai no cabeçalho de cada token e identifica a chave que o assinou.
        var kid = Convert.ToHexString(SHA256.HashData(rsaPublica.ExportSubjectPublicKeyInfo()))[..16].ToLowerInvariant();

        Privada = new RsaSecurityKey(rsa) { KeyId = kid };
        Publica = new RsaSecurityKey(rsaPublica) { KeyId = kid };
    }

    public static ChavesJwt CarregarOuCriar(string pasta)
    {
        var ficheiroPrivada = Path.Combine(pasta, "chave-privada.pem");
        var ficheiroPublica = Path.Combine(pasta, "chave-publica.pem");

        // 2048 bits: o tamanho mínimo hoje recomendado para RSA.
        var rsa = RSA.Create(2048);

        if (File.Exists(ficheiroPrivada))
        {
            rsa.ImportFromPem(File.ReadAllText(ficheiroPrivada));
        }
        else
        {
            Directory.CreateDirectory(pasta);
            File.WriteAllText(ficheiroPrivada, rsa.ExportPkcs8PrivateKeyPem());
            // O git ignora tudo o que estiver nesta pasta: a chave privada nunca é publicada.
            File.WriteAllText(Path.Combine(pasta, ".gitignore"), "*\n");
        }

        var chaves = new ChavesJwt(rsa);
        if (!File.Exists(ficheiroPublica))
        {
            File.WriteAllText(ficheiroPublica, chaves.PublicaPem);
        }

        return chaves;
    }
}
