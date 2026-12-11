using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/members")]
[Authorize]
public sealed class MembersController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "members.view")]
    public async Task<ActionResult<IReadOnlyList<MemberDto>>> GetAll(CancellationToken cancellationToken)
    {
        var members = await db.Members.AsNoTracking().Where(member => member.IsActive)
            .OrderBy(member => member.Id).ToListAsync(cancellationToken);
        return Ok(members.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "members.view")]
    public async Task<ActionResult<MemberDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var member = await db.Members.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        return member is null ? NotFound() : Ok(ToDto(member));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "members.manage")]
    public async Task<ActionResult<MemberDto>> Create(SaveMemberRequest request, CancellationToken cancellationToken)
    {
        var member = new BtsMember();
        Apply(member, request);
        db.Members.Add(member);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, ToDto(member));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "members.manage")]
    public async Task<ActionResult<MemberDto>> Update(int id, SaveMemberRequest request, CancellationToken cancellationToken)
    {
        var member = await db.Members.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (member is null) return NotFound();
        Apply(member, request);
        member.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(member));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "members.manage")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var member = await db.Members.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (member is null) return NotFound();
        member.IsActive = false;
        member.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void Apply(BtsMember member, SaveMemberRequest request)
    {
        member.Name = request.Name.Trim();
        member.StageName = request.StageName.Trim();
        member.Position = request.Position?.Trim();
        member.Description = request.Description.Trim();
        member.ImageUrl = request.ImageUrl?.Trim();
        member.IsActive = request.IsActive;
    }

    private static MemberDto ToDto(BtsMember member) =>
        new(member.Id, member.Name, member.StageName, member.Position, member.Description, member.ImageUrl);
}
