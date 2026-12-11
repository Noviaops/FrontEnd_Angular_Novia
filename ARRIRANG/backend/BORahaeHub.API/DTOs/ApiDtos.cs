using System.ComponentModel.DataAnnotations;

namespace BORahaeHub.API.DTOs;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(12), MaxLength(128)] string Password,
    [Required, MinLength(2), MaxLength(160)] string FullName);

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record AuthUserDto(string Id, string Email, string FullName, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions);
public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, AuthUserDto User);
public sealed record UserSummaryDto(string Id, string Name, string Email, string Role, string Status);

public sealed record ProductDto(
    int Id, string Name, string Description, string Category, string? Brand,
    decimal Price, int Stock, string Status, string? ImageUrl);

public sealed record SaveProductRequest(
    [Required, MinLength(3), MaxLength(160)] string Name,
    [Required, MaxLength(3000)] string Description,
    [Required, MaxLength(100)] string Category,
    [MaxLength(120)] string? Brand,
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true)] decimal Price,
    [Range(0, int.MaxValue)] int Stock,
    [MaxLength(2048), Url] string? ImageUrl);

public sealed record TodoDto(int Id, string Title, string Category, string? Description, bool Done, DateTime? DueDate);
public sealed record SaveTodoRequest(
    [Required, MinLength(3), MaxLength(200)] string Title,
    [Required, MaxLength(80)] string Category,
    [MaxLength(2000)] string? Description,
    bool IsCompleted,
    DateTime? DueDate);

public sealed record SaleItemRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, int.MaxValue)] int Quantity);

public sealed record SaleItemDto(int Id, int ProductId, string Product, int Quantity, decimal UnitPrice, decimal Subtotal);
public sealed record SaleDto(
    int Id, string Number, string Buyer, int ProductId, string Product,
    int Quantity, decimal Subtotal, decimal Ppn, decimal Total, DateTime Date, string Status,
    IReadOnlyList<SaleItemDto> Items);
public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PerPage,
    int LastPage);
public sealed record SaveSaleRequest(
    [Required, MinLength(3), MaxLength(160)] string Buyer,
    IReadOnlyList<SaleItemRequest>? Items,
    [Required, RegularExpression("^(Pending|Paid|Cancelled)$")] string Status,
    [MaxLength(1000)] string? Notes,
    [Range(0, int.MaxValue)] int ProductId = 0,
    [Range(0, int.MaxValue)] int Quantity = 0);
public sealed record BulkDeleteSalesRequest(
    [Required, MinLength(1)] IReadOnlyList<int> Ids);
public sealed record BulkDeleteProductsRequest(
    [Required, MinLength(1)] IReadOnlyList<int> Ids);
public sealed record CreateOrderRequest(
    [Range(1, int.MaxValue)] int? ProductId = null,
    [Range(1, int.MaxValue)] int? Quantity = null,
    IReadOnlyList<SaleItemRequest>? Items = null);

public sealed record MenuDto(
    int Id, string Label, string Route, string Icon, int? ParentId,
    int SortOrder, string? PermissionKey, IReadOnlyList<MenuDto> Children);
public sealed record FlatMenuDto(int Id, string Label, string Route, string Icon, int? ParentId, int SortOrder, string? PermissionKey);
public sealed record SaveMenuRequest(
    [Required, MinLength(1), MaxLength(100)] string Label,
    [Required, MaxLength(300)] string Route,
    [Required, MaxLength(100)] string Icon,
    int? ParentId,
    int SortOrder,
    bool IsActive,
    [MaxLength(120)] string? PermissionKey);

public sealed record CreateUserRequest(
    [Required, MinLength(2), MaxLength(160)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(12), MaxLength(128)] string Password,
    [Required] string Role,
    bool IsActive);
public sealed record UpdateUserRequest(
    [Required, MinLength(2), MaxLength(160)] string FullName,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required] string Role,
    bool IsActive);
public sealed record RolePermissionsDto(string Id, string Name, IReadOnlyList<string> Permissions);
public sealed record PermissionDto(string Key, string Description);
public sealed record UpdateRolePermissionsRequest(IReadOnlyList<string> PermissionKeys);

public sealed record MemberDto(int Id, string Name, string StageName, string? Position, string Description, string? ImageUrl);
public sealed record SaveMemberRequest(
    [Required, MaxLength(160)] string Name,
    [Required, MaxLength(100)] string StageName,
    [MaxLength(160)] string? Position,
    [MaxLength(3000)] string Description,
    [MaxLength(2048), Url] string? ImageUrl,
    bool IsActive);

public sealed record AlbumTrackDto(int Id, int TrackNumber, string Title, string? Duration);
public sealed record AlbumDto(int Id, string Title, string Description, DateTime? ReleaseDate, string? CoverImageUrl, IReadOnlyList<AlbumTrackDto> Tracks);
public sealed record SaveAlbumRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(4000)] string Description,
    DateTime? ReleaseDate,
    [MaxLength(2048), Url] string? CoverImageUrl,
    bool IsActive,
    IReadOnlyList<SaveAlbumTrackRequest>? Tracks);
public sealed record SaveAlbumTrackRequest(
    [Range(1, int.MaxValue)] int TrackNumber,
    [Required, MaxLength(200)] string Title,
    [MaxLength(12)] string? Duration);

public sealed record StayDto(
    int Id, string Name, string City, string Area, DateOnly CheckIn, DateOnly CheckOut,
    int Capacity, decimal Price, string Description, string Contact, bool Available);
public sealed record SaveStayRequest(
    [Required, MaxLength(200)] string Name,
    [Required, MaxLength(120)] string City,
    [Required, MaxLength(400)] string Area,
    DateOnly CheckIn,
    DateOnly CheckOut,
    [Range(1, 10000)] int Capacity,
    [Range(typeof(decimal), "0", "999999999999.99", ParseLimitsInInvariantCulture = true)] decimal Price,
    [Required, MaxLength(3000)] string Description,
    [Required, MaxLength(300)] string Contact,
    bool Available);

public sealed record DashboardSummaryDto(int TotalProducts, int TotalSales, int TotalTransactions, int TotalUsers, int TotalTodos, int TotalStock);
public sealed record MonthlySalesDto(int Year, int Month, decimal Total, int Transactions);
public sealed record DashboardProductDto(int Id, string Name, string Category, int Sold, int Stock);
