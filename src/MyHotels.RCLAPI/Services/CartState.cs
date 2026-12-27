using System.Text.Json;
using Microsoft.JSInterop;
using MyHotels.RCLAPI.DTO;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// Reserva provisória (carrinho). Pode ser preenchida por um utilizador anónimo;
/// só a efetivação exige login de Cliente. Regra: todos os alojamentos são do mesmo hotel.
/// Fica também guardada no dispositivo (localStorage), para sobreviver ao recarregar da página
/// que acontece no login da Web (o cookie de sessão só se cria numa resposta HTTP).
/// </summary>
public sealed class CartState(IJSRuntime js)
{
    private const string StorageKey = "myhotels.carrinho";
    private readonly List<CartItem> _items = [];
    private bool _carregado;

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

        Mudou();
        return null;
    }

    public void Clear()
    {
        _items.Clear();
        Mudou();
    }

    /// <summary>Esvazia o carrinho e espera que o dispositivo também fique vazio (antes de recarregar a página).</summary>
    public async Task LimparAsync()
    {
        _items.Clear();
        Changed?.Invoke();
        await GuardarAsync();
    }

    /// <summary>Lê o carrinho guardado no dispositivo (uma vez). Usa JS interop: chamar em OnAfterRenderAsync.</summary>
    public async Task CarregarAsync()
    {
        if (_carregado) return;
        _carregado = true;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            var guardados = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<List<ItemGuardado>>(json);
            if (guardados is { Count: > 0 } && _items.Count == 0)
            {
                _items.AddRange(guardados.Select(g => new CartItem(g.AccommodationId, g.HotelId, g.Name, g.HotelName, g.UnitPrice, g.Stock, g.Quantity)));
                Changed?.Invoke();
            }
        }
        catch (JsonException)
        {
            // valor corrompido: começa com o carrinho vazio
        }
    }

    private void Mudou()
    {
        Changed?.Invoke();
        _ = GuardarAsync();
    }

    private async Task GuardarAsync()
    {
        try
        {
            var dados = _items.Select(i => new ItemGuardado(i.AccommodationId, i.HotelId, i.Name, i.HotelName, i.UnitPrice, i.Stock, i.Quantity));
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(dados));
        }
        catch (Exception ex) when (ex is InvalidOperationException or JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Sem JS disponível (pré-renderização ou circuito fechado): fica só em memória.
        }
    }

    private sealed record ItemGuardado(int AccommodationId, int HotelId, string Name, string HotelName, decimal UnitPrice, int Stock, int Quantity);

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

        Mudou();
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
