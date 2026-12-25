namespace MyHotels.Domain.Entities;

// Os valores numéricos estão gravados na base de dados: não alterar a ordem.
public enum BookingStatus
{
    Pending,
    Confirmed,
    Rejected,
    Paid,
    Cancelled
}

public static class BookingStatusExtensions
{
    /// <summary>Nome do estado em português (para a Gestão e relatórios).</summary>
    public static string Descricao(this BookingStatus status) => status switch
    {
        BookingStatus.Pending => "Pendente",
        BookingStatus.Paid => "Paga",
        BookingStatus.Confirmed => "Confirmada",
        BookingStatus.Rejected => "Rejeitada",
        BookingStatus.Cancelled => "Cancelada",
        _ => status.ToString()
    };
}
