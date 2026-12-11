using BORahaeHub.API.Authorization;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
public sealed class SalesController(SaleService sales) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.view")]
    public async Task<ActionResult<object>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? page,
        [FromQuery] int? perPage,
        [FromQuery] string? sort,
        [FromQuery] string? sortDirection,
        CancellationToken cancellationToken)
    {
        if (page is not null || perPage is not null || sort is not null || sortDirection is not null)
        {
            return Ok(await sales.GetPagedAsync(
                CurrentUserId, IsAdmin, search, status, from, to,
                page ?? 1, perPage ?? 10, sort ?? "date", sortDirection ?? "desc",
                cancellationToken));
        }

        return Ok(await sales.GetAllAsync(CurrentUserId, IsAdmin, search, status, from, to, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.view")]
    public async Task<ActionResult<SaleDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var sale = await sales.GetByIdAsync(id, CurrentUserId, IsAdmin, cancellationToken);
        return sale is null ? NotFound() : Ok(sale);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.create")]
    public async Task<ActionResult<SaleDto>> Create(SaveSaleRequest request, CancellationToken cancellationToken)
    {
        var result = await sales.CreateAsync(request, CurrentUserId, cancellationToken);
        if (result.Error is not null) return Conflict(new { message = result.Error });
        return CreatedAtAction(nameof(GetById), new { id = result.Sale!.Id }, result.Sale);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.update")]
    public async Task<ActionResult<SaleDto>> Update(int id, SaveSaleRequest request, CancellationToken cancellationToken)
    {
        var result = await sales.UpdateAsync(id, request, CurrentUserId, IsAdmin, cancellationToken);
        if (result.Sale is null && result.Error is null) return NotFound();
        if (result.Error is not null) return Conflict(new { message = result.Error });
        return Ok(result.Sale);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        return await sales.DeleteAsync(id, CurrentUserId, IsAdmin, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpPost("bulk-delete")]
    [Authorize(Policy = PermissionCatalog.Prefix + "sales.delete")]
    public async Task<IActionResult> BulkDelete(BulkDeleteSalesRequest request, CancellationToken cancellationToken)
    {
        var deleted = await sales.BulkDeleteAsync(request.Ids, CurrentUserId, IsAdmin, cancellationToken);
        return Ok(new { deleted });
    }
}
