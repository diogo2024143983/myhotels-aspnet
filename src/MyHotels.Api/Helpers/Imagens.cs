using Microsoft.AspNetCore.Mvc;

namespace MyHotels.Api.Helpers;

/// <summary>
/// As imagens são guardadas na base de dados (byte[]) pela Gestão de Hotéis.
/// A API devolve-as num endpoint próprio para o frontend as poder usar num &lt;img src&gt;.
/// </summary>
public static class Imagens
{
    public static string ContentType(string? nomeFicheiro) =>
        Path.GetExtension(nomeFicheiro)?.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

    public static IActionResult Ficheiro(ControllerBase controller, byte[]? imagem, string? nomeFicheiro)
    {
        if (imagem is null || imagem.Length == 0)
        {
            return controller.NotFound();
        }

        controller.Response.Headers.CacheControl = "public,max-age=300";
        return controller.File(imagem, ContentType(nomeFicheiro));
    }
}
