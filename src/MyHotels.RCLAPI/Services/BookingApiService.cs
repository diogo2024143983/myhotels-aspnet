using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// Registo e reservas. Os pedidos de reservas levam o token de acesso da <see cref="SessaoCliente"/>
/// no cabeçalho Authorization. Se a API responder 401 (token expirado), a sessão é renovada com o
/// refresh token e o pedido é repetido uma vez. Os erros da API são devolvidos ao componente.
/// </summary>
public sealed class BookingApiService(HttpClient httpClient, SessaoCliente sessao)
{
    public async Task<ApiResult<bool>> RegisterAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync("api/Auth/register-cliente", request, cancellationToken);
        return response.IsSuccessStatusCode
            ? new ApiResult<bool>(true, null)
            : new ApiResult<bool>(false, await ApiErros.MensagemAsync(response, "Não foi possível concluir o registo.", cancellationToken));
    }

    public async Task<ApiResult<int>> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(HttpMethod.Post, "api/Bookings", () => JsonContent.Create(request), cancellationToken);
        var result = await ApiErros.LerAsync<IdResponse>(response, "Não foi possível criar a reserva.", cancellationToken);
        return new ApiResult<int>(result.Value?.Id ?? 0, result.Error);
    }

    public Task<ApiResult<bool>> PayAsync(int bookingId, CancellationToken cancellationToken = default) =>
        PostAsync($"api/Bookings/{bookingId}/pay", "O pagamento não foi concluído.", cancellationToken);

    public Task<ApiResult<bool>> CancelAsync(int bookingId, CancellationToken cancellationToken = default) =>
        PostAsync($"api/Bookings/{bookingId}/cancel", "Não foi possível cancelar a reserva.", cancellationToken);

    public async Task<ApiResult<IReadOnlyList<BookingSummaryDto>>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(HttpMethod.Get, "api/Bookings/mine", null, cancellationToken);
        var result = await ApiErros.LerAsync<List<BookingSummaryDto>>(response, "Não foi possível carregar o histórico de reservas.", cancellationToken);
        return new ApiResult<IReadOnlyList<BookingSummaryDto>>(result.Value ?? [], result.Error);
    }

    /// <summary>
    /// Pedido autenticado: leva o token de acesso; se a API responder 401, renova a sessão e repete
    /// uma vez. O conteúdo é criado por uma função porque um HttpContent não se pode enviar duas vezes.
    /// </summary>
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, Func<HttpContent>? content, CancellationToken cancellationToken)
    {
        var token = await sessao.ObterTokenAsync();
        var response = await EnviarAsync(method, url, content, token, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized && token is not null && await sessao.RenovarAsync(token))
        {
            response.Dispose();
            response = await EnviarAsync(method, url, content, await sessao.ObterTokenAsync(), cancellationToken);
        }

        return response;
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpMethod method, string url, Func<HttpContent>? content, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content?.Invoke() };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await httpClient.SendAsync(request, cancellationToken);
    }

    private async Task<ApiResult<bool>> PostAsync(string url, string fallback, CancellationToken cancellationToken)
    {
        var response = await SendAsync(HttpMethod.Post, url, null, cancellationToken);
        return response.IsSuccessStatusCode
            ? new ApiResult<bool>(true, null)
            : new ApiResult<bool>(false, await ApiErros.MensagemAsync(response, fallback, cancellationToken));
    }

    private sealed record IdResponse(int Id);
}
