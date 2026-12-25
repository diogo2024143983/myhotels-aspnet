using Microsoft.EntityFrameworkCore;
using MyHotels.Domain.Entities;
using MyHotels.Infrastructure.Data;

namespace MyHotels.Infrastructure.Reservas;

/// <summary>
/// Mudanças de estado das reservas e respetiva atualização de stock, usadas pela API (cliente)
/// e pela Gestão de Hotéis (funcionários). Cada método altera a reserva carregada (com Items)
/// e devolve null se correu bem ou a mensagem de erro; quem chama faz SaveChanges.
/// </summary>
public static class RegrasReservas
{
    /// <summary>Pagamento (simulado): Pendente → Paga, desconta o stock.</summary>
    public static async Task<string?> PagarAsync(ApplicationDbContext db, Booking booking, CancellationToken ct = default)
    {
        if (!booking.PodePagar)
        {
            return $"A reserva #{booking.Id} está {booking.Status.Descricao()} e não pode ser paga.";
        }

        var erro = await DescontarStockAsync(db, booking, ct);
        if (erro is not null)
        {
            return erro;
        }

        booking.Status = BookingStatus.Paid;
        return null;
    }

    /// <summary>Confirmação pelo hotel: só depois de paga.</summary>
    public static string? Confirmar(Booking booking)
    {
        if (!booking.PodeConfirmar)
        {
            return booking.Status == BookingStatus.Pending
                ? $"A reserva #{booking.Id} ainda não foi paga."
                : $"A reserva #{booking.Id} está {booking.Status.Descricao()} e não pode ser confirmada.";
        }

        booking.Status = BookingStatus.Confirmed;
        return null;
    }

    /// <summary>Rejeição pelo hotel (Pendente ou Paga). Repõe o stock; numa reserva paga o reembolso é simulado.</summary>
    public static async Task<string?> RejeitarAsync(ApplicationDbContext db, Booking booking, CancellationToken ct = default)
    {
        if (!booking.PodeRejeitar)
        {
            return $"A reserva #{booking.Id} está {booking.Status.Descricao()} e não pode ser rejeitada.";
        }

        await ReporStockAsync(db, booking, ct);
        booking.Status = BookingStatus.Rejected;
        return null;
    }

    /// <summary>Cancelamento pelo cliente (Pendente ou Paga, antes do check-in). Repõe o stock.</summary>
    public static async Task<string?> CancelarAsync(ApplicationDbContext db, Booking booking, CancellationToken ct = default)
    {
        if (!booking.PodeCancelar(DateOnly.FromDateTime(DateTime.Today)))
        {
            return "Esta reserva já não pode ser cancelada.";
        }

        await ReporStockAsync(db, booking, ct);
        booking.Status = BookingStatus.Cancelled;
        return null;
    }

    /// <summary>Expedição (simulada) dos documentos de reserva: só para reservas confirmadas.</summary>
    public static string? ExpedirDocumentos(Booking booking)
    {
        if (!booking.PodeExpedirDocumentos)
        {
            return booking.DocumentsExpedited
                ? $"Os documentos da reserva #{booking.Id} já foram expedidos."
                : $"A reserva #{booking.Id} tem de estar confirmada para expedir os documentos.";
        }

        booking.DocumentsExpedited = true;
        return null;
    }

    private static async Task<string?> DescontarStockAsync(ApplicationDbContext db, Booking booking, CancellationToken ct)
    {
        if (booking.StockUpdated)
        {
            return null;
        }

        var alojamentos = await AlojamentosAsync(db, booking, ct);
        foreach (var item in booking.Items)
        {
            var alojamento = alojamentos.GetValueOrDefault(item.AccommodationId);
            if (alojamento is null || alojamento.Stock < item.Quantity)
            {
                return $"Não há stock suficiente de {alojamento?.Name ?? "um alojamento"} para a reserva #{booking.Id}.";
            }
        }

        foreach (var item in booking.Items)
        {
            alojamentos[item.AccommodationId].Stock -= item.Quantity;
        }

        booking.StockUpdated = true;
        return null;
    }

    private static async Task ReporStockAsync(ApplicationDbContext db, Booking booking, CancellationToken ct)
    {
        if (!booking.StockUpdated)
        {
            return;
        }

        var alojamentos = await AlojamentosAsync(db, booking, ct);
        foreach (var item in booking.Items)
        {
            if (alojamentos.TryGetValue(item.AccommodationId, out var alojamento))
            {
                alojamento.Stock += item.Quantity;
            }
        }

        booking.StockUpdated = false;
    }

    private static Task<Dictionary<int, Accommodation>> AlojamentosAsync(ApplicationDbContext db, Booking booking, CancellationToken ct)
    {
        var ids = booking.Items.Select(i => i.AccommodationId).Distinct().ToList();
        return db.Accommodations.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
    }
}
