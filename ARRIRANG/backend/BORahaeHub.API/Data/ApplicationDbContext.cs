using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ArmyTodo> Todos => Set<ArmyTodo>();
    public DbSet<SaleRecord> Sales => Set<SaleRecord>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<MenuItem> Menus => Set<MenuItem>();
    public DbSet<BtsMember> Members => Set<BtsMember>();
    public DbSet<Album> Albums => Set<Album>();
    public DbSet<AlbumTrack> AlbumTracks => Set<AlbumTrack>();
    public DbSet<StaySharing> StaySharings => Set<StaySharing>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FullName).HasMaxLength(160).IsRequired();
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasOne(token => token.User).WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Permission>().HasKey(permission => permission.Key);
        builder.Entity<Permission>().Property(permission => permission.Key).HasMaxLength(120);
        builder.Entity<RolePermission>().HasKey(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionKey });
        builder.Entity<RolePermission>().HasOne(rolePermission => rolePermission.Role).WithMany().HasForeignKey(rolePermission => rolePermission.RoleId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<RolePermission>().HasOne(rolePermission => rolePermission.Permission).WithMany().HasForeignKey(rolePermission => rolePermission.PermissionKey).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Product>().Property(product => product.Price).HasPrecision(18, 2);
        builder.Entity<Product>().HasIndex(product => product.Name);
        builder.Entity<ArmyTodo>().HasOne(todo => todo.User).WithMany().HasForeignKey(todo => todo.UserId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SaleRecord>(entity =>
        {
            entity.HasIndex(sale => sale.TransactionNumber).IsUnique();
            entity.Property(sale => sale.TotalAmount).HasPrecision(18, 2);
            entity.HasOne(sale => sale.User).WithMany().HasForeignKey(sale => sale.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SaleItem>(entity =>
        {
            entity.Property(item => item.UnitPrice).HasPrecision(18, 2);
            entity.Property(item => item.Subtotal).HasPrecision(18, 2);
            entity.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Sale).WithMany(sale => sale.Items).HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MenuItem>(entity =>
        {
            entity.Property(menu => menu.Name).HasMaxLength(100).IsRequired();
            entity.Property(menu => menu.Route).HasMaxLength(300).IsRequired();
            entity.Property(menu => menu.Icon).HasMaxLength(100).IsRequired();
            entity.Property(menu => menu.PermissionKey).HasMaxLength(120);
            entity.HasOne(menu => menu.Parent).WithMany(menu => menu.Children).HasForeignKey(menu => menu.ParentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AlbumTrack>().HasOne(track => track.Album).WithMany(album => album.Tracks).HasForeignKey(track => track.AlbumId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<StaySharing>().Property(stay => stay.Price).HasPrecision(18, 2);
        builder.Entity<StaySharing>().HasOne(stay => stay.User).WithMany().HasForeignKey(stay => stay.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
