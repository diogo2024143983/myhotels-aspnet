using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MyHotels.Shared.Data.DTO;

namespace MyHotels.Shared.Data.Services;

/// <summary>
/// Autenticação e reservas. Os pedidos de reservas levam o token JWT da <see cref="SessaoCliente"/>
/// no cabeçalho Authorization; os erros da API ({ "message": "..." }) são devolvidos ao componente.
/// </summary>
public sealed class BookingApiService(HttpClient httpClient, SessaoCliente sessao)
{
    public async Task<ApiResult<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/Auth/login", request, cancellationToken);
        return await ReadAsync<AuthResponse>(response, "Login falhou. Verifique as credenciais.", cancellationToken);
    }

    public async Task<ApiResult<bool>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/Auth/register-cliente", request, cancellationToken);
        return response.IsSuccessStatusCode
            ? new ApiResult<bool>(true, null)
            : new ApiResult<bool>(false, await ErrorAsync(response, "Não foi possível concluir o registo.", cancellationToken));
    }

    public async Task<ApiResult<int>> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(HttpMethod.Post, "api/Bookings", JsonContent.Create(request), cancellationToken);
        var result = await ReadAsync<IdResponse>(response, "Não foi possível criar a reserva.", cancellationToken);
        return new ApiResult<int>(result.Value?.Id ?? 0, result.Error);
    }

    public Task<ApiResult<bool>> PayAsync(int bookingId, CancellationToken cancellationToken = default) =>
        PostAsync($"api/Bookings/{bookingId}/pay", "O pagamento não foi concluído.", cancellationToken);

    public Task<ApiResult<bool>> CancelAsync(int bookingId, CancellationToken cancellationToken = default) =>
        PostAsync($"api/Bookings/{bookingId}/cancel", "Não foi possível cancelar a reserva.", cancellationToken);

    public async Task<ApiResult<IReadOnlyList<BookingSummaryDto>>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(HttpMethod.Get, "api/Bookings/mine", null, cancellationToken);
        var result = await ReadAsync<List<BookingSummaryDto>>(response, "Não foi possível carregar o histórico de reservas.", cancellationToken);
        return new ApiResult<IReadOnlyList<BookingSummaryDto>>(result.Value ?? [], result.Error);
    }

    /// <summary>Pedido autenticado: acrescenta o token JWT da sessão.</summary>
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, HttpContent? content, CancellationToken cancellationToken)
    {
        await sessao.CarregarAsync();
        using var request = new HttpRequestMessage(method, url) { Content = content };
        if (sessao.Token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sessao.Token);
        }

        return await httpClient.SendAsync(request, cancellationToken);
    }

    private async Task<ApiResult<bool>> PostAsync(string url, string fallback, CancellationToken cancellationToken)
    {
        var response = await SendAsync(HttpMethod.Post, url, null, cancellationToken);
        return response.IsSuccessStatusCode
            ? new ApiResult<bool>(true, null)
            : new ApiResult<bool>(false, await ErrorAsync(response, fallback, cancellationToken));
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return new ApiResult<T>(default, await ErrorAsync(response, fallback, cancellationToken));
        }

        return new ApiResult<T>(await response.Content.ReadFromJsonAsync<T>(cancellationToken), null);
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            return "Esta operação está reservada a contas de Cliente.";
        }

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && response.Content.Headers.ContentLength is null or 0)
        {
            return "A sessão expirou. Inicie sessão novamente.";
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

    private sealed record IdResponse(int Id);
}
