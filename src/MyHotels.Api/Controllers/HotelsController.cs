using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyHotels.Api.Helpers;
using MyHotels.Infrastructure.Data;

namespace MyHotels.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HotelsController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>Hotéis ativos (1.º friso do frontend).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetActiveHotels(CancellationToken cancellationToken)
    {
        var hotels = await db.Hotels
            .AsNoTracking()
            .Where(hotel => hotel.IsActive)
            .OrderBy(hotel => hotel.Name)
            .Select(hotel => new
            {
                hotel.Id,
                hotel.Name,
                hotel.City,
                hotel.Description,
                hotel.Stars,
                hotel.ImagePath,
                ImageUrl = hotel.Image != null ? "api/Hotels/" + hotel.Id + "/imagem" : null,
                AccommodationCount = hotel.Accommodations.Count(a => a.IsActive && a.IsListed)
            })
            .ToListAsync(cancellationToken);

        return Ok(hotels);
    }

    /// <summary>Imagem do hotel guardada na base de dados.</summary>
    [HttpGet("{id:int}/imagem")]
    [AllowAnonymous]
    public async Task<IActionResult> GetImage(int id, CancellationToken cancellationToken)
    {
        var hotel = await db.Hotels
            .AsNoTracking()
            .Where(x => x.Id == id && x.IsActive)
            .Select(x => new { x.Image, x.ImagePath })
            .FirstOrDefaultAsync(cancellationToken);

        return Imagens.Ficheiro(this, hotel?.Image, hotel?.ImagePath);
    }
}
