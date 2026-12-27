namespace MyHotels.RCLAPI.DTO;

/// <param name="Aplicacao">Web ou MAUI: a API guarda um refresh token por aplicação.</param>
public sealed record LoginRequest(string Email, string Password, string Aplicacao = "Web");

public sealed record RefreshRequest(string RefreshToken);

public sealed record RegisterCustomerRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? Nif,
    string? Phone,
    string? PostalCode,
    string? Address);

/// <summary>Resposta do login e da renovação: token de acesso (JWT RS256, curto) e refresh token (uso único).</summary>
public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    string Email,
    IReadOnlyList<string> Roles);

public sealed record BookingItemRequest(int AccommodationId, int Quantity);

public sealed record CreateBookingRequest(
    DateOnly CheckIn,
    DateOnly CheckOut,
    IReadOnlyList<BookingItemRequest> Items);

public sealed record BookingSummaryDto(
    int Id,
    DateOnly CheckIn,
    DateOnly CheckOut,
    string Status,
    decimal Total,
    DateTime CreatedAtUtc,
    bool DocumentsExpedited,
    string HotelName,
    IReadOnlyList<BookingItemSummaryDto> Items)
{
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;

    /// <summary>Estado em português para mostrar ao cliente.</summary>
    public string StatusLabel => Status switch
    {
        "Pending" => "Pendente (por pagar)",
        "Paid" => "Paga (a aguardar confirmação)",
        "Confirmed" => "Confirmada",
        "Rejected" => "Rejeitada",
        "Cancelled" => "Cancelada",
        _ => Status
    };

    public bool CanPay => Status == "Pending";

    public bool CanCancel => Status is "Pending" or "Paid"
                             && CheckIn > DateOnly.FromDateTime(DateTime.Today);
}

public sealed record BookingItemSummaryDto(
    int AccommodationId,
    string AccommodationName,
    int Quantity,
    decimal UnitPrice);

/// <summary>Resultado de uma chamada à API: valor ou mensagem de erro.</summary>
public sealed record ApiResult<T>(T? Value, string? Error)
{
    public bool Ok => Error is null;
}
