using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/stay-sharings")]
[Authorize]
public sealed class StaySharingsController(ApplicationDbContext db) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "stay-sharing.view")]
    public async Task<ActionResult<IReadOnlyList<StayDto>>> GetAll(
        [FromQuery] string? city,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var query = db.StaySharings.AsNoTracking().Where(stay => stay.IsActive);
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(stay => stay.City.Contains(city));
        if (from.HasValue) query = query.Where(stay => stay.CheckOutDate >= from.Value);
        if (to.HasValue) query = query.Where(stay => stay.CheckInDate <= to.Value);
        if (status == "Available") query = query.Where(stay => stay.AvailabilityStatus == "Available");
        if (status == "Unavailable") query = query.Where(stay => stay.AvailabilityStatus == "Unavailable");
        var items = await query.OrderBy(stay => stay.CheckInDate).ToListAsync(cancellationToken);
        return Ok(items.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "stay-sharing.view")]
    public async Task<ActionResult<StayDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var stay = await db.StaySharings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        return stay is null ? NotFound() : Ok(ToDto(stay));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "stay-sharing.manage")]
    public async Task<ActionResult<StayDto>> Create(SaveStayRequest request, CancellationToken cancellationToken)
    {
        if (request.CheckOut <= request.CheckIn) return BadRequest(new { message = "Check-out must be later than check-in." });
        var stay = new StaySharing { UserId = CurrentUserId };
        Apply(stay, request);
        db.StaySharings.Add(stay);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = stay.Id }, ToDto(stay));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "stay-sharing.manage")]
    public async Task<ActionResult<StayDto>> Update(int id, SaveStayRequest request, CancellationToken cancellationToken)
    {
        if (request.CheckOut <= request.CheckIn) return BadRequest(new { message = "Check-out must be later than check-in." });
        var stay = await db.StaySharings.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (stay is null || (!IsAdmin && stay.UserId != CurrentUserId)) return NotFound();
        Apply(stay, request);
        stay.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(stay));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "stay-sharing.manage")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var stay = await db.StaySharings.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (stay is null || (!IsAdmin && stay.UserId != CurrentUserId)) return NotFound();
        stay.IsActive = false;
        stay.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void Apply(StaySharing stay, SaveStayRequest request)
    {
        stay.Title = request.Name.Trim();
        stay.City = request.City.Trim();
        stay.Address = request.Area.Trim();
        stay.CheckInDate = request.CheckIn;
        stay.CheckOutDate = request.CheckOut;
        stay.Capacity = request.Capacity;
        stay.Price = request.Price;
        stay.Description = request.Description.Trim();
        stay.ContactInformation = request.Contact.Trim();
        stay.AvailabilityStatus = request.Available ? "Available" : "Unavailable";
    }

    private static StayDto ToDto(StaySharing stay) =>
        new(stay.Id, stay.Title, stay.City, stay.Address, stay.CheckInDate, stay.CheckOutDate,
            stay.Capacity, stay.Price, stay.Description, stay.ContactInformation,
            stay.AvailabilityStatus == "Available");
}
