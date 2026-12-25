namespace MyHotels.Domain.Entities;

/// <summary>
/// Reserva de um cliente: um ou mais alojamentos (com quantidades) de um só hotel, entre duas datas.
/// Fluxo de estados:
///   Pending (criada) → Paid (paga, stock descontado) → Confirmed (confirmada pelo hotel) → documentos expedidos.
///   Pending/Paid → Rejected (pelo hotel) ou Cancelled (pelo cliente, antes do check-in); o stock é reposto.
/// </summary>
public sealed class Booking
{
    public int Id { get; set; }
    public required string CustomerId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public decimal Total { get; set; }
    public bool StockUpdated { get; set; }
    public bool DocumentsExpedited { get; set; }
    public ICollection<BookingItem> Items { get; set; } = [];

    public int Noites => CheckOut.DayNumber - CheckIn.DayNumber;

    public bool PodePagar => Status == BookingStatus.Pending;

    public bool PodeConfirmar => Status == BookingStatus.Paid;

    public bool PodeRejeitar => Status is BookingStatus.Pending or BookingStatus.Paid;

    public bool PodeExpedirDocumentos => Status == BookingStatus.Confirmed && !DocumentsExpedited;

    public bool PodeCancelar(DateOnly hoje) =>
        Status is BookingStatus.Pending or BookingStatus.Paid && CheckIn > hoje;

    /// <summary>Total = soma de preço unitário × quantidade × noites.</summary>
    public decimal CalcularTotal() => Items.Sum(i => i.UnitPrice * i.Quantity) * Noites;
}
