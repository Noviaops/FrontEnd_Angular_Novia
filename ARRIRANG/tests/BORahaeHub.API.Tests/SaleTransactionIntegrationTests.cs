using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using BORahaeHub.API.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BORahaeHub.API.Tests;

public sealed class SaleTransactionIntegrationTests
{
    private const string Master =
        "Server=.\\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public async Task Successful_multi_item_sale_persists_and_deducts_stock()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using (var db = fixture.CreateContext())
        {
            var user = await SeedUserAsync(db, "multi-success");
            var first = await SeedProductAsync(db, "Success A", 100m, 10);
            var second = await SeedProductAsync(db, "Success B", 50m, 8);
            var service = new SaleService(db);

            var result = await service.CreateAsync(
                new SaveSaleRequest(
                    "Integration Buyer",
                    [
                        new SaleItemRequest(first.Id, 2),
                        new SaleItemRequest(second.Id, 3),
                    ],
                    "Paid",
                    "isolated test"),
                user.Id,
                CancellationToken.None);

            Assert.NotNull(result.Sale);
            Assert.Null(result.Error);
            Assert.Equal(2, result.Sale.Items.Count);
            Assert.Equal(350m, result.Sale.Subtotal);
            Assert.Equal(8.75m, result.Sale.Ppn);
            Assert.Equal(358.75m, result.Sale.Total);

            var products = await db.Products.OrderBy(product => product.Id).ToListAsync();
            Assert.Equal(8, products.Single(product => product.Id == first.Id).Stock);
            Assert.Equal(5, products.Single(product => product.Id == second.Id).Stock);
        }
    }

    [Fact]
    public async Task Insufficient_stock_for_second_item_rolls_back_all_changes()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using (var db = fixture.CreateContext())
        {
            var user = await SeedUserAsync(db, "stock-rollback");
            var first = await SeedProductAsync(db, "Rollback A", 100m, 10);
            var second = await SeedProductAsync(db, "Rollback B", 50m, 1);

            var result = await new SaleService(db).CreateAsync(
                new SaveSaleRequest(
                    "Rollback Buyer",
                    [
                        new SaleItemRequest(first.Id, 2),
                        new SaleItemRequest(second.Id, 5),
                    ],
                    "Pending",
                    null),
                user.Id,
                CancellationToken.None);

            Assert.NotNull(result.Error);
            Assert.Null(result.Sale);
            Assert.False(await db.Sales.AnyAsync());
            Assert.False(await db.SaleItems.AnyAsync());
            Assert.Equal(10, (await db.Products.SingleAsync(product => product.Id == first.Id)).Stock);
            Assert.Equal(1, (await db.Products.SingleAsync(product => product.Id == second.Id)).Stock);
        }
    }

    [Fact]
    public async Task Invalid_product_reference_does_not_persist_sale_or_stock_changes()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using (var db = fixture.CreateContext())
        {
            var user = await SeedUserAsync(db, "invalid-product");
            var product = await SeedProductAsync(db, "Valid Product", 25m, 4);

            var result = await new SaleService(db).CreateAsync(
                new SaveSaleRequest(
                    "Invalid Buyer",
                    [
                        new SaleItemRequest(product.Id, 1),
                        new SaleItemRequest(987654, 1),
                    ],
                    "Pending",
                    null),
                user.Id,
                CancellationToken.None);

            Assert.NotNull(result.Error);
            Assert.Null(result.Sale);
            Assert.False(await db.Sales.AnyAsync());
            Assert.Equal(4, (await db.Products.SingleAsync(item => item.Id == product.Id)).Stock);
        }
    }

    [Fact]
    public async Task Concurrent_purchase_prevents_negative_or_over_sold_stock()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using (var seedDb = fixture.CreateContext())
        {
            await SeedUserAsync(seedDb, "concurrency-user");
            await SeedProductAsync(seedDb, "One In Stock", 100m, 1);
        }

        var outcomes = await Task.WhenAll(
            PurchaseAsync(fixture, "Concurrent A"),
            PurchaseAsync(fixture, "Concurrent B"));

        Assert.Equal(1, outcomes.Count(outcome => outcome.Succeeded));
        Assert.Equal(1, outcomes.Count(outcome => !outcome.Succeeded));

        await using var verifyDb = fixture.CreateContext();
        var stock = await verifyDb.Products.SingleAsync();
        Assert.Equal(0, stock.Stock);
        Assert.Equal(1, await verifyDb.Sales.CountAsync());
    }

    private static async Task<(bool Succeeded, string? Error)> PurchaseAsync(TestDatabase fixture, string buyer)
    {
        await using var db = fixture.CreateContext();
        var user = await db.Users.SingleAsync();
        var product = await db.Products.SingleAsync();
        try
        {
            var result = await new SaleService(db).CreateAsync(
                new SaveSaleRequest(
                    buyer,
                    [new SaleItemRequest(product.Id, 1)],
                    "Pending",
                    null),
                user.Id,
                CancellationToken.None);
            return (result.Sale is not null, result.Error);
        }
        catch (DbUpdateException exception)
        {
            return (false, exception.Message);
        }
        catch (SqlException exception)
        {
            return (false, exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return (false, exception.Message);
        }
    }

    private static async Task<ApplicationUser> SeedUserAsync(ApplicationDbContext db, string suffix)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = $"{suffix}@phase20.test",
            Email = $"{suffix}@phase20.test",
            FullName = suffix,
            EmailConfirmed = true,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Product> SeedProductAsync(
        ApplicationDbContext db,
        string name,
        decimal price,
        int stock)
    {
        var product = new Product
        {
            Name = name,
            Description = "Isolated Phase 20 test data",
            Category = "Test",
            Price = price,
            Stock = stock,
            IsActive = true,
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string _name;
        private readonly string _connectionString;

        private TestDatabase(string name)
        {
            _name = name;
            _connectionString =
                $"Server=.\\SQLEXPRESS;Database={name};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";
        }

        public static async Task<TestDatabase> CreateAsync()
        {
            var fixture = new TestDatabase($"BORahaeHub_Phase20_{Guid.NewGuid():N}");
            await using var master = new SqlConnection(Master);
            await master.OpenAsync();
            await using (var command = master.CreateCommand())
            {
                command.CommandText =
                    $"CREATE DATABASE [{fixture._name}]";
                await command.ExecuteNonQueryAsync();
            }

            await using var db = fixture.CreateContext();
            await db.Database.EnsureCreatedAsync();
            return fixture;
        }

        public ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(_connectionString)
                .Options;
            return new ApplicationDbContext(options);
        }

        public async ValueTask DisposeAsync()
        {
            await using var master = new SqlConnection(Master);
            await master.OpenAsync();
            await using var command = master.CreateCommand();
            command.CommandText =
                $"ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_name}]";
            await command.ExecuteNonQueryAsync();
        }
    }
}
