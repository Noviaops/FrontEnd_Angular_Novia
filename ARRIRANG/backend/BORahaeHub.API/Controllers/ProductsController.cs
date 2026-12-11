using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public sealed class ProductsController(ApplicationDbContext db) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.view")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] string? sort,
        [FromQuery] string? sortDirection,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = db.Products.AsNoTracking().Where(product => product.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(product => product.Name.Contains(search) || product.Description.Contains(search));
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(product => product.Category == category);

        var descending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Product> ordered = sort?.ToLowerInvariant() switch
        {
            "name" => descending ? query.OrderByDescending(product => product.Name) : query.OrderBy(product => product.Name),
            "category" => descending ? query.OrderByDescending(product => product.Category) : query.OrderBy(product => product.Category),
            "price" => descending ? query.OrderByDescending(product => product.Price) : query.OrderBy(product => product.Price),
            "stock" => descending ? query.OrderByDescending(product => product.Stock) : query.OrderBy(product => product.Stock),
            "status" => descending ? query.OrderByDescending(product => product.Stock) : query.OrderBy(product => product.Stock),
            _ => descending ? query.OrderByDescending(product => product.Name) : query.OrderBy(product => product.Name),
        };
        var products = await ordered
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(products.Select(ToDto).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.view")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        return product is null ? NotFound() : Ok(ToDto(product));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.create")]
    public async Task<ActionResult<ProductDto>> Create(SaveProductRequest request, CancellationToken cancellationToken)
    {
        if (await db.Products.AnyAsync(
            product => product.IsActive && product.Name.ToLower() == request.Name.Trim().ToLower(),
            cancellationToken))
        {
            return Conflict(new { message = "A product with the same name already exists." });
        }
        var product = new Product();
        Apply(product, request);
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ToDto(product));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.update")]
    public async Task<ActionResult<ProductDto>> Update(int id, SaveProductRequest request, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (product is null) return NotFound();
        if (await db.Products.AnyAsync(
            item => item.IsActive && item.Id != id && item.Name.ToLower() == request.Name.Trim().ToLower(),
            cancellationToken))
        {
            return Conflict(new { message = "A product with the same name already exists." });
        }
        Apply(product, request);
        product.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(product));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.delete")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        if (product is null) return NotFound();
        if (await db.SaleItems.AnyAsync(item => item.ProductId == id, cancellationToken))
        {
            return Conflict(new { message = "Produk tidak dapat dihapus karena sudah tercatat dalam transaksi." });
        }

        db.Products.Remove(product);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("bulk-delete")]
    [Authorize(Policy = PermissionCatalog.Prefix + "products.delete")]
    public async Task<IActionResult> BulkDelete(BulkDeleteProductsRequest request, CancellationToken cancellationToken)
    {
        var uniqueIds = request.Ids.Where(id => id > 0).Distinct().ToArray();
        if (uniqueIds.Length == 0) return BadRequest(new { message = "No valid product IDs were provided." });

        var products = await db.Products
            .Where(product => uniqueIds.Contains(product.Id) && product.IsActive)
            .ToListAsync(cancellationToken);

        var referencedProductIds = await db.SaleItems
            .Where(item => uniqueIds.Contains(item.ProductId))
            .Select(item => item.ProductId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        if (referencedProductIds.Length > 0)
        {
            var referencedNames = products
                .Where(product => referencedProductIds.Contains(product.Id))
                .Select(product => product.Name);
            return Conflict(new
            {
                message = $"Produk berikut tidak dapat dihapus karena sudah tercatat dalam transaksi: {string.Join(", ", referencedNames)}.",
            });
        }

        foreach (var product in products)
        {
            db.Products.Remove(product);
        }
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { deleted = products.Count });
    }

    private static void Apply(Product product, SaveProductRequest request)
    {
        product.Name = request.Name.Trim();
        product.Description = request.Description.Trim();
        product.Category = request.Category.Trim();
        product.Brand = request.Brand?.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.ImageUrl = request.ImageUrl?.Trim();
    }

    private static ProductDto ToDto(Product product) => new(
        product.Id,
        product.Name,
        product.Description,
        product.Category,
        product.Brand,
        product.Price,
        product.Stock,
        product.Stock == 0 ? "Sold out" : product.Stock < 10 ? "Low stock" : "In stock",
        product.ImageUrl);
}
