using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/albums")]
[Authorize]
public sealed class AlbumsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "albums.view")]
    public async Task<ActionResult<IReadOnlyList<AlbumDto>>> GetAll(CancellationToken cancellationToken)
    {
        var albums = await db.Albums.AsNoTracking().Include(album => album.Tracks)
            .Where(album => album.IsActive).OrderBy(album => album.Title).ToListAsync(cancellationToken);
        return Ok(albums.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "albums.view")]
    public async Task<ActionResult<AlbumDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var album = await db.Albums.AsNoTracking().Include(item => item.Tracks)
            .SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        return album is null ? NotFound() : Ok(ToDto(album));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "albums.manage")]
    public async Task<ActionResult<AlbumDto>> Create(SaveAlbumRequest request, CancellationToken cancellationToken)
    {
        var album = new Album();
        Apply(album, request);
        db.Albums.Add(album);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = album.Id }, ToDto(album));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "albums.manage")]
    public async Task<ActionResult<AlbumDto>> Update(int id, SaveAlbumRequest request, CancellationToken cancellationToken)
    {
        var album = await db.Albums.Include(item => item.Tracks).SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (album is null) return NotFound();
        Apply(album, request);
        album.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(album));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "albums.manage")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var album = await db.Albums.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (album is null) return NotFound();
        album.IsActive = false;
        album.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static void Apply(Album album, SaveAlbumRequest request)
    {
        album.Title = request.Title.Trim();
        album.Description = request.Description.Trim();
        album.ReleaseDate = request.ReleaseDate;
        album.CoverImageUrl = request.CoverImageUrl?.Trim();
        album.IsActive = request.IsActive;

        if (request.Tracks is null) return;
        album.Tracks.Clear();
        foreach (var track in request.Tracks.OrderBy(item => item.TrackNumber))
        {
            album.Tracks.Add(new AlbumTrack
            {
                TrackNumber = track.TrackNumber,
                Title = track.Title.Trim(),
                Duration = track.Duration?.Trim(),
            });
        }
    }

    private static AlbumDto ToDto(Album album) =>
        new(album.Id, album.Title, album.Description, album.ReleaseDate, album.CoverImageUrl,
            album.Tracks.OrderBy(track => track.TrackNumber)
                .Select(track => new AlbumTrackDto(track.Id, track.TrackNumber, track.Title, track.Duration)).ToArray());
}
