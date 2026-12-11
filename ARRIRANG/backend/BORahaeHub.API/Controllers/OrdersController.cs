using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using BORahaeHub.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Viewer")]
public sealed class OrdersController(
    SaleService sales,
    UserManager<ApplicationUser> users) : ApiControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SaleDto>> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var buyer = await users.FindByIdAsync(CurrentUserId);
        if (buyer is null || !buyer.IsActive) return Unauthorized();

        var items = request.Items is { Count: > 0 }
            ? request.Items
            : request.ProductId.HasValue && request.Quantity.HasValue
                ? [new SaleItemRequest(request.ProductId.Value, request.Quantity.Value)]
                : [];
        if (items.Count is < 1 or > 5)
        {
            return BadRequest(new { message = "Choose between 1 and 5 different products per order." });
        }
        if (items.Any(item => item.ProductId < 1 || item.Quantity < 1))
        {
            return BadRequest(new { message = "Product IDs and quantities must be positive." });
        }
        if (items.Select(item => item.ProductId).Distinct().Count() != items.Count)
        {
            return BadRequest(new { message = "Each product may only appear once per order." });
        }

        var result = await sales.CreateAsync(
            new SaveSaleRequest(
                buyer.FullName,
                items,
                "Pending",
                null),
            CurrentUserId,
            cancellationToken);
        if (result.Error is not null) return Conflict(new { message = result.Error });

        return Created($"/api/sales/{result.Sale!.Id}", result.Sale);
    }
}
