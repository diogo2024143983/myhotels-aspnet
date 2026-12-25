using System.Text.Json;
using Microsoft.JSInterop;

namespace MyHotels.RCLAPI.Services;

/// <summary>
/// Alojamentos favoritos do visitante (coração no carrossel). Ficam guardados no dispositivo
/// (localStorage), por isso não exigem sessão iniciada e mantêm-se entre visitas.
/// </summary>
public sealed class FavoritosState(IJSRuntime js)
{
    private const string StorageKey = "myhotels.favoritos";
    private readonly HashSet<int> _ids = [];
    private bool _carregado;

    public event Action? Changed;

    public IReadOnlyCollection<int> Ids => _ids;
    public int Total => _ids.Count;
    public bool Contem(int id) => _ids.Contains(id);

    /// <summary>Lê os favoritos do dispositivo (uma vez). Usa JS interop: chamar em OnAfterRenderAsync.</summary>
    public async Task CarregarAsync()
    {
        if (_carregado) return;
        _carregado = true;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrWhiteSpace(json))
            {
                foreach (var id in JsonSerializer.Deserialize<int[]>(json) ?? []) _ids.Add(id);
            }
        }
        catch (JsonException)
        {
            // valor corrompido: começa sem favoritos
        }
        Changed?.Invoke();
    }

    public async Task AlternarAsync(int id)
    {
        if (!_ids.Remove(id)) _ids.Add(id);
        await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(_ids));
        Changed?.Invoke();
    }
}
