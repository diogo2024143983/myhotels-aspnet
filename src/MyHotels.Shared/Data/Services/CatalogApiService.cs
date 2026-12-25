using System.Net.Http.Json;
using MyHotels.Shared.Data.DTO;
using MyHotels.Shared.Data.Interfaces;

namespace MyHotels.Shared.Data.Services;

/// <summary>Catálogo público (sem autenticação): hotéis, categorias e alojamentos.</summary>
public sealed class CatalogApiService(HttpClient httpClient) : ICatalogApi
{
    public async Task<IReadOnlyList<HotelDto>> GetHotelsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<HotelDto>>("api/Hotels", cancellationToken) ?? [];

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<CategoryDto>>("api/Categories", cancellationToken) ?? [];

    public async Task<IReadOnlyList<AccommodationDto>> GetAccommodationsAsync(
        int? hotelId = null,
        int? categoryId = null,
        string? search = null,
        string? sort = null,
        CancellationToken cancellationToken = default)
    {
        var parts = new List<string>();
        if (hotelId is > 0) parts.Add($"hotelId={hotelId}");
        if (categoryId is > 0) parts.Add($"categoryId={categoryId}");
        if (!string.IsNullOrWhiteSpace(search)) parts.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(sort)) parts.Add($"sort={Uri.EscapeDataString(sort)}");

        var query = "api/Accommodations" + (parts.Count > 0 ? "?" + string.Join("&", parts) : string.Empty);
        return await httpClient.GetFromJsonAsync<List<AccommodationDto>>(query, cancellationToken) ?? [];
    }

    public Task<AccommodationDto?> GetFeaturedAsync(CancellationToken cancellationToken = default) =>
        GetOrNullAsync("api/Accommodations/featured", cancellationToken);

    public Task<AccommodationDto?> GetAccommodationAsync(int id, CancellationToken cancellationToken = default) =>
        GetOrNullAsync($"api/Accommodations/{id}", cancellationToken);

    private async Task<AccommodationDto?> GetOrNullAsync(string url, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync(url, cancellationToken);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<AccommodationDto>(cancellationToken)
            : null;
    }
}
