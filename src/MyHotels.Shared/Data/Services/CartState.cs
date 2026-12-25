using MyHotels.Shared.Data.DTO;

namespace MyHotels.Shared.Data.Services;

/// <summary>
/// Reserva provisória (carrinho). Pode ser preenchida por um utilizador anónimo;
/// só a efetivação exige login de Cliente. Regra: todos os alojamentos são do mesmo hotel.
/// </summary>
public sealed class CartState
{
    private readonly List<CartItem> _items = [];

    public IReadOnlyList<CartItem> Items => _items;
    public decimal TotalPorNoite => _items.Sum(x => x.UnitPrice * x.Quantity);
    public event Action? Changed;

    /// <summary>Acrescenta unidades de um alojamento. Devolve null se correu bem, ou a mensagem de erro.</summary>
    public string? Add(AccommodationDto accommodation, int quantity = 1)
    {
        if (!accommodation.IsAvailableForBooking)
        {
            return $"{accommodation.Name} não está disponível para reserva online.";
        }

        if (quantity <= 0)
        {
            return "A quantidade tem de ser pelo menos 1.";
        }

        if (_items.Count > 0 && _items[0].HotelId != accommodation.HotelId)
        {
            return $"A reserva atual é do hotel {_items[0].HotelName}. Uma reserva só pode ter alojamentos de um hotel: termine-a ou limpe-a primeiro.";
        }

        var existing = _items.FirstOrDefault(x => x.AccommodationId == accommodation.Id);
        var total = (existing?.Quantity ?? 0) + quantity;
        if (total > accommodation.Stock)
        {
            return $"Só existem {accommodation.Stock} unidade(s) disponíveis de {accommodation.Name}.";
        }

        if (existing is null)
        {
            _items.Add(new CartItem(
                accommodation.Id,
                accommodation.HotelId,
                accommodation.Name,
                accommodation.HotelName,
                accommodation.FinalPrice,
                accommodation.Stock,
                quantity));
        }
        else
        {
            existing.Quantity = total;
        }

        Changed?.Invoke();
        return null;
    }

    public void Clear()
    {
        _items.Clear();
        Changed?.Invoke();
    }

    public void SetQuantity(int accommodationId, int quantity)
    {
        var item = _items.FirstOrDefault(value => value.AccommodationId == accommodationId);
        if (item is null) return;
        if (quantity <= 0)
        {
            _items.Remove(item);
        }
        else
        {
            item.Quantity = Math.Min(quantity, item.Stock);
        }

        Changed?.Invoke();
    }

    public sealed class CartItem(
        int accommodationId,
        int hotelId,
        string name,
        string hotelName,
        decimal unitPrice,
        int stock,
        int quantity)
    {
        public int AccommodationId { get; } = accommodationId;
        public int HotelId { get; } = hotelId;
        public string Name { get; } = name;
        public string HotelName { get; } = hotelName;
        public decimal UnitPrice { get; } = unitPrice;
        public int Stock { get; } = stock;
        public int Quantity { get; set; } = quantity;
    }
}
