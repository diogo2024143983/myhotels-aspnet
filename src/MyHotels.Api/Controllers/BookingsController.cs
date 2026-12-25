using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyHotels.Domain.Entities;
using MyHotels.Domain.Identity;
using MyHotels.Infrastructure.Data;
using MyHotels.Infrastructure.Reservas;

namespace MyHotels.Api.Controllers;

/// <summary>
/// Reservas do cliente autenticado (JWT, perfil Cliente).
/// Fluxo: Pendente → (pagamento) Paga → (funcionário) Confirmada → documentos expedidos.
/// O cliente pode cancelar enquanto a reserva está Pendente ou Paga e o check-in ainda não chegou.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.Cliente)]
public sealed class BookingsController(ApplicationDbContext db) : ControllerBase
{
    /// <summary>Número máximo de noites numa reserva online.</summary>
    public const int MaxNoites = 30;

    public sealed record BookingItemRequest(int AccommodationId, int Quantity);

    public sealed record CreateBookingRequest(
        DateOnly CheckIn,
        DateOnly CheckOut,
        IReadOnlyList<BookingItemRequest> Items);

    /// <summary>Histórico de reservas do cliente, com os alojamentos de cada uma.</summary>
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var bookings = await db.Bookings
            .AsNoTracking()
            .Where(x => x.CustomerId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.CheckIn,
                x.CheckOut,
                Status = x.Status.ToString(),
                x.Total,
                x.CreatedAtUtc,
                x.DocumentsExpedited,
                HotelName = x.Items.Select(i => i.Accommodation!.Hotel!.Name).FirstOrDefault() ?? string.Empty,
                Items = x.Items.Select(i => new
                {
                    i.AccommodationId,
                    AccommodationName = i.Accommodation!.Name,
                    i.Quantity,
                    i.UnitPrice
                })
            })
            .ToListAsync(cancellationToken);

        return Ok(bookings);
    }

    /// <summary>Cria uma reserva pendente (um só hotel, uma ou mais unidades de cada alojamento).</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || !await ClienteAtivoAsync(userId, cancellationToken))
        {
            return Unauthorized(new { message = "A conta de cliente não está ativa." });
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            return BadRequest(new { message = "A reserva não tem alojamentos." });
        }

        var hoje = DateOnly.FromDateTime(DateTime.Today);
        var noites = request.CheckOut.DayNumber - request.CheckIn.DayNumber;
        if (request.CheckIn < hoje || noites <= 0)
        {
            return BadRequest(new { message = "As datas são inválidas: o check-in não pode ser no passado e o check-out tem de ser depois do check-in." });
        }

        if (noites > MaxNoites)
        {
            return BadRequest(new { message = $"Uma reserva online tem no máximo {MaxNoites} noites." });
        }

        var requestedItems = request.Items
            .GroupBy(item => item.AccommodationId)
            .Select(group => new BookingItemRequest(group.Key, group.Sum(item => item.Quantity)))
            .ToList();
        if (requestedItems.Any(item => item.Quantity <= 0))
        {
            return BadRequest(new { message = "As quantidades devem ser positivas." });
        }

        var accommodationIds = requestedItems.Select(x => x.AccommodationId).ToList();
        var accommodations = await db.Accommodations
            .Where(x => accommodationIds.Contains(x.Id)
                        && x.IsActive
                        && x.IsListed
                        && x.IsAvailableForBooking
                        && x.Hotel != null
                        && x.Hotel.IsActive)
            .ToListAsync(cancellationToken);

        if (accommodations.Count != accommodationIds.Count)
        {
            return BadRequest(new { message = "Um ou mais alojamentos não estão disponíveis para reserva." });
        }

        if (accommodations.Select(x => x.HotelId).Distinct().Count() != 1)
        {
            return BadRequest(new { message = "Uma reserva só pode incluir alojamentos do mesmo hotel." });
        }

        var booking = new Booking
        {
            CustomerId = userId,
            CheckIn = request.CheckIn,
            CheckOut = request.CheckOut,
            Status = BookingStatus.Pending
        };

        foreach (var item in requestedItems)
        {
            var accommodation = accommodations.First(x => x.Id == item.AccommodationId);
            if (item.Quantity > accommodation.Stock)
            {
                return BadRequest(new { message = $"Stock insuficiente para {accommodation.Name} (disponível: {accommodation.Stock})." });
            }

            booking.Items.Add(new BookingItem
            {
                AccommodationId = accommodation.Id,
                Quantity = item.Quantity,
                UnitPrice = accommodation.FinalPrice
            });
        }

        booking.Total = booking.CalcularTotal();
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetMine), null, new { booking.Id, booking.Total, Status = booking.Status.ToString() });
    }

    /// <summary>Pagamento simulado: a reserva passa a Paga e o stock é descontado.</summary>
    [HttpPost("{id:int}/pay")]
    public async Task<IActionResult> Pay(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || !await ClienteAtivoAsync(userId, cancellationToken))
        {
            return Unauthorized(new { message = "A conta de cliente não está ativa." });
        }

        var booking = await db.Bookings
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.Id == id && item.CustomerId == userId, cancellationToken);
        if (booking is null)
        {
            return NotFound();
        }

        if (booking.Status is BookingStatus.Paid or BookingStatus.Confirmed)
        {
            return Ok(new { booking.Id, Status = booking.Status.ToString(), booking.Total }); // já paga
        }

        var erro = await RegrasReservas.PagarAsync(db, booking, cancellationToken);
        if (erro is not null)
        {
            return BadRequest(new { message = erro });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { booking.Id, Status = booking.Status.ToString(), booking.Total });
    }

    /// <summary>Cancelamento pelo cliente (Pendente ou Paga, antes do check-in). Repõe o stock.</summary>
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var booking = await db.Bookings
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.Id == id && item.CustomerId == userId, cancellationToken);
        if (booking is null)
        {
            return NotFound();
        }

        var erro = await RegrasReservas.CancelarAsync(db, booking, cancellationToken);
        if (erro is not null)
        {
            return BadRequest(new { message = erro });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { booking.Id, Status = booking.Status.ToString() });
    }

    // O token JWT pode ainda ser válido depois de o staff inativar a conta: confirmar sempre na BD.
    private Task<bool> ClienteAtivoAsync(string userId, CancellationToken cancellationToken) =>
        db.Users.AnyAsync(u => u.Id == userId && u.IsActive && u.CustomerStatus == CustomerStatus.Active, cancellationToken);
}
