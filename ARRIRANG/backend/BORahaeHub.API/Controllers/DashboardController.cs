using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = PermissionCatalog.Prefix + "dashboard.view")]
public sealed class DashboardController(ApplicationDbContext db, Services.SaleService sales) : ApiControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary(CancellationToken cancellationToken)
    {
        var totalProducts = await db.Products.CountAsync(item => item.IsActive, cancellationToken);
        var totalSalesQuery = db.Sales.AsNoTracking().Where(item => item.Status != "Cancelled");
        var totalSales = IsAdmin ? await totalSalesQuery.CountAsync(cancellationToken)
            : await totalSalesQuery.CountAsync(item => item.UserId == CurrentUserId, cancellationToken);
        var totalTransactions = IsAdmin ? await db.Sales.CountAsync(cancellationToken)
            : await db.Sales.CountAsync(item => item.UserId == CurrentUserId, cancellationToken);
        var totalUsers = User.HasClaim(PermissionCatalog.ClaimType, "users.view")
            ? await db.Users.CountAsync(user => user.IsActive, cancellationToken)
            : 0;
        var todosQuery = db.Todos.AsNoTracking();
        var totalTodos = IsAdmin ? await todosQuery.CountAsync(cancellationToken)
            : await todosQuery.CountAsync(todo => todo.UserId == CurrentUserId, cancellationToken);
        var totalStock = await db.Products.Where(item => item.IsActive).SumAsync(item => (int?)item.Stock, cancellationToken) ?? 0;
        return Ok(new DashboardSummaryDto(totalProducts, totalSales, totalTransactions, totalUsers, totalTodos, totalStock));
    }

    [HttpGet("sales-summary")]
    public async Task<ActionResult<IReadOnlyList<MonthlySalesDto>>> SalesSummary(
        [FromQuery] int months = 6,
        CancellationToken cancellationToken = default)
    {
        months = Math.Clamp(months, 1, 24);
        var start = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1).AddMonths(-(months - 1));
        var query = db.Sales.AsNoTracking().Where(sale => sale.TransactionDate >= start && sale.Status != "Cancelled");
        if (!IsAdmin) query = query.Where(sale => sale.UserId == CurrentUserId);
        var values = await query.GroupBy(sale => new { sale.TransactionDate.Year, sale.TransactionDate.Month })
            .Select(group => new MonthlySalesDto(group.Key.Year, group.Key.Month, group.Sum(sale => sale.TotalAmount), group.Count()))
            .ToListAsync(cancellationToken);
        var byMonth = values.ToDictionary(value => (value.Year, value.Month));
        var result = Enumerable.Range(0, months).Select(offset =>
        {
            var month = start.AddMonths(offset);
            return byMonth.GetValueOrDefault((month.Year, month.Month))
                ?? new MonthlySalesDto(month.Year, month.Month, 0, 0);
        }).ToArray();
        return Ok(result);
    }

    [HttpGet("recent-transactions")]
    public async Task<ActionResult<IReadOnlyList<SaleDto>>> RecentTransactions(CancellationToken cancellationToken)
    {
        var result = await sales.GetAllAsync(CurrentUserId, IsAdmin, null, null, null, null, cancellationToken);
        return Ok(result.Take(10).ToArray());
    }

    [HttpGet("popular-products")]
    public async Task<ActionResult<IReadOnlyList<DashboardProductDto>>> PopularProducts(CancellationToken cancellationToken)
    {
        var items = db.SaleItems.AsNoTracking().Where(item => item.Sale.Status != "Cancelled");
        if (!IsAdmin) items = items.Where(item => item.Sale.UserId == CurrentUserId);

        var ranked = items
            .GroupBy(item => new
            {
                item.ProductId,
                item.ProductNameSnapshot,
                item.Product.Category,
                item.Product.Stock,
            })
            .Select(group => new
            {
                group.Key.ProductId,
                group.Key.ProductNameSnapshot,
                group.Key.Category,
                group.Key.Stock,
                Sold = group.Sum(item => item.Quantity),
            });
        var result = await ranked
            .OrderByDescending(item => item.Sold)
            .ThenBy(item => item.ProductNameSnapshot)
            .Take(3)
            .Select(item => new DashboardProductDto(
                item.ProductId,
                item.ProductNameSnapshot,
                item.Category,
                item.Sold,
                item.Stock))
            .ToArrayAsync(cancellationToken);
        return Ok(result);
    }
}
