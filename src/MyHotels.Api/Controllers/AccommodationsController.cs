using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyHotels.Api.Helpers;
using MyHotels.Domain.Entities;
using MyHotels.Infrastructure.Data;

namespace MyHotels.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AccommodationsController(ApplicationDbContext db) : ControllerBase
{
    public sealed record AccommodationResponse(
        int Id,
        string Name,
        string? Description,
        int Capacity,
        int Stock,
        decimal FinalPrice,
        string? ImagePath,
        string? ImageUrl,
        bool IsAvailableForBooking,
        int HotelId,
        string HotelName,
        string City,
        int Stars,
        int CategoryId,
        string CategoryName,
        string AvailabilityMode);

    // Projeção comum a todos os endpoints (traduzida para SQL pelo EF Core).
    private static readonly Expression<Func<Accommodation, AccommodationResponse>> Projecao = x =>
        new AccommodationResponse(
            x.Id,
            x.Name,
            x.Description,
            x.Capacity,
            x.Stock,
            x.FinalPrice,
            x.ImagePath,
            x.Image != null ? "api/Accommodations/" + x.Id + "/imagem" : null,
            x.IsAvailableForBooking && x.Stock > 0,
            x.HotelId,
            x.Hotel!.Name,
            x.Hotel.City,
            x.Hotel.Stars,
            x.CategoryId,
            x.Category!.Name,
            x.AvailabilityMode!.Name);

    /// <summary>Alojamentos visíveis no frontend: ativos, listados e de hotéis/categorias ativos.</summary>
    private IQueryable<Accommodation> Visiveis() =>
        db.Accommodations
            .AsNoTracking()
            .Where(x => x.IsActive
                        && x.IsListed
                        && x.Hotel != null && x.Hotel.IsActive
                        && x.Category != null && x.Category.IsActive);

    /// <summary>Lista os alojamentos visíveis, com filtros opcionais.</summary>
    /// <param name="hotelId">Filtra por hotel.</param>
    /// <param name="categoryId">Filtra por categoria.</param>
    /// <param name="search">Texto a procurar no nome, descrição ou cidade.</param>
    /// <param name="bookableOnly">Só os disponíveis para reserva online.</param>
    /// <param name="sort">name (omissão), price, priceDesc ou stars.</param>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<AccommodationResponse>>> GetVisible(
        [FromQuery] int? hotelId,
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] bool bookableOnly,
        [FromQuery] string? sort,
        CancellationToken cancellationToken)
    {
        var query = Visiveis();

        if (hotelId is > 0)
        {
            query = query.Where(x => x.HotelId == hotelId);
        }

        if (categoryId is > 0)
        {
            query = query.Where(x => x.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var termo = search.Trim();
            query = query.Where(x => x.Name.Contains(termo)
                                     || (x.Description != null && x.Description.Contains(termo))
                                     || x.Hotel!.City.Contains(termo));
        }

        if (bookableOnly)
        {
            query = query.Where(x => x.IsAvailableForBooking && x.Stock > 0);
        }

        query = sort?.ToLowerInvariant() switch
        {
            "price" => query.OrderBy(x => x.FinalPrice),
            "pricedesc" => query.OrderByDescending(x => x.FinalPrice),
            "stars" => query.OrderByDescending(x => x.Hotel!.Stars).ThenBy(x => x.Name),
            _ => query.OrderBy(x => x.Name)
        };

        return Ok(await query.Select(Projecao).ToListAsync(cancellationToken));
    }

    /// <summary>Alojamento em destaque, escolhido aleatoriamente entre os reserváveis.</summary>
    [HttpGet("featured")]
    [AllowAnonymous]
    public async Task<ActionResult<AccommodationResponse>> GetFeatured(CancellationToken cancellationToken)
    {
        var candidatos = Visiveis().Where(x => x.IsAvailableForBooking && x.Stock > 0);
        var total = await candidatos.CountAsync(cancellationToken);
        if (total == 0)
        {
            return NotFound();
        }

        var featured = await candidatos
            .OrderBy(x => x.Id)
            .Skip(Random.Shared.Next(total))
            .Select(Projecao)
            .FirstAsync(cancellationToken);

        return Ok(featured);
    }

    /// <summary>Detalhe de um alojamento visível.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<AccommodationResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await Visiveis()
            .Where(x => x.Id == id)
            .Select(Projecao)
            .FirstOrDefaultAsync(cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Imagem do alojamento guardada na base de dados.</summary>
    [HttpGet("{id:int}/imagem")]
    [AllowAnonymous]
    public async Task<IActionResult> GetImage(int id, CancellationToken cancellationToken)
    {
        var item = await Visiveis()
            .Where(x => x.Id == id)
            .Select(x => new { x.Image, x.ImagePath })
            .FirstOrDefaultAsync(cancellationToken);

        return Imagens.Ficheiro(this, item?.Image, item?.ImagePath);
    }
}
