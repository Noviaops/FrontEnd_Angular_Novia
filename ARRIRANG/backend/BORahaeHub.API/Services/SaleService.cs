using System.Data;
using Microsoft.Data.SqlClient;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Services;

public sealed class SaleService(ApplicationDbContext db)
{
    private const decimal PpnRate = 0.025m;
    private static readonly HashSet<string> SortColumns =
        new(StringComparer.OrdinalIgnoreCase) { "number", "buyer", "product", "quantity", "total", "date", "status" };

    public static (decimal Subtotal, decimal Ppn, decimal Total) CalculateTotals(decimal subtotal)
    {
        var ppn = decimal.Round(subtotal * PpnRate, 2, MidpointRounding.AwayFromZero);
        return (decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero),
            ppn,
            decimal.Round(subtotal, 2, MidpointRounding.AwayFromZero) + ppn);
    }

    public async Task<IReadOnlyList<SaleDto>> GetAllAsync(
        string userId,
        bool isAdmin,
        string? search,
        string? status,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken)
    {
        var query = db.Sales.AsNoTracking().Include(sale => sale.Items).AsQueryable();
        if (!isAdmin) query = query.Where(sale => sale.UserId == userId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(sale => sale.TransactionNumber.Contains(search) || sale.BuyerName.Contains(search));
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            query = query.Where(sale => sale.Status == status);
        if (from.HasValue) query = query.Where(sale => sale.TransactionDate >= from.Value);
        if (to.HasValue) query = query.Where(sale => sale.TransactionDate < to.Value.Date.AddDays(1));
        var sales = await query.OrderByDescending(sale => sale.TransactionDate).ToListAsync(cancellationToken);
        return sales.Select(ToDto).ToArray();
    }

    public async Task<PagedResultDto<SaleDto>> GetPagedAsync(
        string userId,
        bool isAdmin,
        string? search,
        string? status,
        DateTime? from,
        DateTime? to,
        int page,
        int perPage,
        string sort,
        string sortDirection,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        perPage = Math.Clamp(perPage, 1, 100);
        if (!SortColumns.Contains(sort)) sort = "date";
        var descending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        var query = db.Sales.AsNoTracking().Include(sale => sale.Items).AsQueryable();
        if (!isAdmin) query = query.Where(sale => sale.UserId == userId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(sale => sale.TransactionNumber.Contains(search) || sale.BuyerName.Contains(search));
        if (!string.IsNullOrWhiteSpace(status) && status != "All")
            query = query.Where(sale => sale.Status == status);
        if (from.HasValue) query = query.Where(sale => sale.TransactionDate >= from.Value);
        if (to.HasValue) query = query.Where(sale => sale.TransactionDate < to.Value.Date.AddDays(1));

        var total = await query.CountAsync(cancellationToken);
        var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)perPage));
        page = Math.Min(page, lastPage);
        var ordered = sort.ToLowerInvariant() switch
        {
            "number" => descending ? query.OrderByDescending(sale => sale.TransactionNumber) : query.OrderBy(sale => sale.TransactionNumber),
            "buyer" => descending ? query.OrderByDescending(sale => sale.BuyerName) : query.OrderBy(sale => sale.BuyerName),
            "product" => descending
                ? query.OrderByDescending(sale => sale.Items.Select(item => item.ProductNameSnapshot).FirstOrDefault())
                : query.OrderBy(sale => sale.Items.Select(item => item.ProductNameSnapshot).FirstOrDefault()),
            "quantity" => descending
                ? query.OrderByDescending(sale => sale.Items.Sum(item => item.Quantity))
                : query.OrderBy(sale => sale.Items.Sum(item => item.Quantity)),
            "total" => descending ? query.OrderByDescending(sale => sale.TotalAmount) : query.OrderBy(sale => sale.TotalAmount),
            "status" => descending ? query.OrderByDescending(sale => sale.Status) : query.OrderBy(sale => sale.Status),
            _ => descending ? query.OrderByDescending(sale => sale.TransactionDate) : query.OrderBy(sale => sale.TransactionDate),
        };

        var sales = await ordered
            .Skip((page - 1) * perPage)
            .Take(perPage)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<SaleDto>(
            sales.Select(ToDto).ToArray(),
            total,
            page,
            perPage,
            lastPage);
    }

    public async Task<SaleDto?> GetByIdAsync(int id, string userId, bool isAdmin, CancellationToken cancellationToken)
    {
        var sale = await db.Sales.AsNoTracking().Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == id && (isAdmin || item.UserId == userId), cancellationToken);
        return sale is null ? null : ToDto(sale);
    }

    public async Task<(SaleDto? Sale, string? Error)> CreateAsync(
        SaveSaleRequest request,
        string userId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sale = new SaleRecord
        {
            TransactionNumber = $"TRX-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..29],
            UserId = userId,
            BuyerName = request.Buyer.Trim(),
            TransactionDate = DateTime.UtcNow,
            Status = request.Status,
            Notes = request.Notes?.Trim(),
        };
        var error = await ReplaceItemsAsync(sale, request.Items, request.ProductId, request.Quantity, cancellationToken);
        if (error is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, error);
        }
        sale.StockRestored = sale.Status == "Cancelled";
        db.Sales.Add(sale);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, "The transaction could not be saved because stock or sale data changed concurrently.");
        }
        catch (SqlException exception) when (exception.Number is 1205)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, "The transaction conflicted with another stock update. Please retry.");
        }
        return (ToDto(sale), null);
    }

    public async Task<(SaleDto? Sale, string? Error)> UpdateAsync(
        int id,
        SaveSaleRequest request,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sale = await db.Sales.Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == id && (isAdmin || item.UserId == userId), cancellationToken);
        if (sale is null) return (null, null);

        if (!sale.StockRestored)
        {
            foreach (var oldItem in sale.Items)
            {
                var oldProduct = await db.Products.SingleOrDefaultAsync(item => item.Id == oldItem.ProductId, cancellationToken);
                if (oldProduct is not null) oldProduct.Stock += oldItem.Quantity;
            }
        }
        db.SaleItems.RemoveRange(sale.Items);
        sale.Items.Clear();
        sale.BuyerName = request.Buyer.Trim();
        sale.Status = request.Status;
        sale.Notes = request.Notes?.Trim();
        var error = await ReplaceItemsAsync(sale, request.Items, request.ProductId, request.Quantity, cancellationToken);
        if (error is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, error);
        }
        sale.StockRestored = sale.Status == "Cancelled";
        sale.UpdatedAt = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, "The transaction could not be updated because stock or sale data changed concurrently.");
        }
        catch (SqlException exception) when (exception.Number is 1205)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ChangeTracker.Clear();
            return (null, "The transaction conflicted with another stock update. Please retry.");
        }
        return (ToDto(sale), null);
    }

    public async Task<bool> DeleteAsync(int id, string userId, bool isAdmin, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sale = await db.Sales.Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == id && (isAdmin || item.UserId == userId), cancellationToken);
        if (sale is null) return false;
        if (!sale.StockRestored)
        {
            foreach (var item in sale.Items)
            {
                var product = await db.Products.SingleOrDefaultAsync(product => product.Id == item.ProductId, cancellationToken);
                if (product is not null) product.Stock += item.Quantity;
            }
        }
        db.Sales.Remove(sale);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int> BulkDeleteAsync(
        IReadOnlyList<int> ids,
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken)
    {
        var uniqueIds = ids.Distinct().ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var sales = await db.Sales.Include(sale => sale.Items)
            .Where(sale => uniqueIds.Contains(sale.Id) && (isAdmin || sale.UserId == userId))
            .ToListAsync(cancellationToken);

        foreach (var sale in sales)
        {
            if (!sale.StockRestored)
            {
                foreach (var item in sale.Items)
                {
                    var product = await db.Products.SingleOrDefaultAsync(
                        product => product.Id == item.ProductId,
                        cancellationToken);
                    if (product is not null) product.Stock += item.Quantity;
                }
            }
        }
        db.Sales.RemoveRange(sales);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return sales.Count;
    }

    private async Task<string?> ReplaceItemsAsync(
        SaleRecord sale,
        IReadOnlyList<SaleItemRequest>? requestedItems,
        int legacyProductId,
        int legacyQuantity,
        CancellationToken cancellationToken)
    {
        var sourceItems = requestedItems is { Count: > 0 }
            ? requestedItems
            : [new SaleItemRequest(legacyProductId, legacyQuantity)];

        var normalized = sourceItems
            .GroupBy(item => item.ProductId)
            .Select(group => new SaleItemRequest(
                group.Key,
                group.Sum(item => item.Quantity)))
            .ToArray();
        if (normalized.Length == 0) return "At least one product is required.";

        decimal subtotal = 0;
        foreach (var requestedItem in normalized)
        {
            var product = await db.Products.SingleOrDefaultAsync(
                item => item.Id == requestedItem.ProductId && item.IsActive,
                cancellationToken);
            if (product is null) return "One or more selected products do not exist or are inactive.";
            if (requestedItem.Quantity < 1) return "Quantity must be greater than zero.";
            if (sale.Status != "Cancelled" && product.Stock < requestedItem.Quantity)
                return "One or more selected products do not have enough stock.";

            if (sale.Status != "Cancelled") product.Stock -= requestedItem.Quantity;
            var itemSubtotal = decimal.Round(product.Price * requestedItem.Quantity, 2, MidpointRounding.AwayFromZero);
            subtotal += itemSubtotal;
            sale.Items.Add(new SaleItem
            {
                ProductId = product.Id,
                ProductNameSnapshot = product.Name,
                Quantity = requestedItem.Quantity,
                UnitPrice = product.Price,
                Subtotal = itemSubtotal,
            });
        }
        var totals = CalculateTotals(subtotal);
        sale.TotalAmount = totals.Total;
        return null;
    }

    private static SaleDto ToDto(SaleRecord sale)
    {
        var items = sale.Items.Select(item =>
            new SaleItemDto(item.Id, item.ProductId, item.ProductNameSnapshot, item.Quantity, item.UnitPrice, item.Subtotal)).ToArray();
        var firstItem = items.FirstOrDefault();
        var subtotal = items.Sum(item => item.Subtotal);
        var totals = CalculateTotals(subtotal);
        return new SaleDto(
            sale.Id,
            sale.TransactionNumber,
            sale.BuyerName,
            firstItem?.ProductId ?? 0,
            firstItem?.Product ?? string.Empty,
            items.Sum(item => item.Quantity),
            totals.Subtotal,
            totals.Ppn,
            totals.Total,
            sale.TransactionDate,
            sale.Status,
            items);
    }
}
