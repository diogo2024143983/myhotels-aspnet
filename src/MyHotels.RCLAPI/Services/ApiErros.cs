using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>Leitura das respostas da API: o valor, ou a mensagem de erro ({ "message": "..." }) para o componente.</summary>
internal static class ApiErros
{
    public static async Task<ApiResult<T>> LerAsync<T>(HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return new ApiResult<T>(default, await MensagemAsync(response, fallback, cancellationToken));
        }

        return new ApiResult<T>(await response.Content.ReadFromJsonAsync<T>(cancellationToken), null);
    }

    public static async Task<string> MensagemAsync(HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return "Esta operação está reservada a contas de Cliente.";
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && response.Content.Headers.ContentLength is null or 0)
        {
            return "A sessão terminou. Inicie sessão novamente.";
        }

        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? fallback;
            }

            // Erros de validação do [ApiController] (ProblemDetails).
            if (json.RootElement.TryGetProperty("errors", out var errors))
            {
                return string.Join(" ", errors.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString())));
            }
        }
        catch (JsonException)
        {
        }

        return fallback;
    }
}
