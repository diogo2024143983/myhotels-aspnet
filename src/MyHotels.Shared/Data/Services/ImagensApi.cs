namespace MyHotels.Shared.Data.Services;

/// <summary>
/// A API devolve apenas o caminho da imagem (ex.: "api/Accommodations/3/imagem");
/// este serviço junta-lhe o endereço da API (mesma ideia do ImagensProdutos das fichas 7 e 8).
/// </summary>
public sealed class ImagensApi(Uri baseUrl)
{
    public const string SemImagem = "_content/MyHotels.Shared/images/sem-imagem.svg";

    public string Url(string? caminho) =>
        string.IsNullOrWhiteSpace(caminho)
            ? SemImagem
            : new Uri(baseUrl, caminho.TrimStart('/')).ToString();
}
