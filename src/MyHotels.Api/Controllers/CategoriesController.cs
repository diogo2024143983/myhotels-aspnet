using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyHotels.Api.Helpers;
using MyHotels.Infrastructure.Data;

namespace MyHotels.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CategoriesController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>Categorias ativas (2.º friso do frontend).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetActive(CancellationToken cancellationToken)
    {
        var categories = await db.AccommodationCategories
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Description,
                ImageUrl = x.Image != null ? "api/Categories/" + x.Id + "/imagem" : null
            })
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    /// <summary>Imagem da categoria guardada na base de dados.</summary>
    [HttpGet("{id:int}/imagem")]
    [AllowAnonymous]
    public async Task<IActionResult> GetImage(int id, CancellationToken cancellationToken)
    {
        var category = await db.AccommodationCategories
            .AsNoTracking()
            .Where(x => x.Id == id && x.IsActive)
            .Select(x => new { x.Image, x.ImagePath })
            .FirstOrDefaultAsync(cancellationToken);

        return Imagens.Ficheiro(this, category?.Image, category?.ImagePath);
    }
}
