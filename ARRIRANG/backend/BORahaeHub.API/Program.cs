using System.Security.Claims;
using System.Text;
using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.Middleware;
using BORahaeHub.API.Models;
using BORahaeHub.API.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Default");
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var missingConfiguration = new List<string>();

if (string.IsNullOrWhiteSpace(connectionString)) missingConfiguration.Add("ConnectionStrings:Default");
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    missingConfiguration.Add("Jwt:Key (at least 32 bytes)");
}
if (string.IsNullOrWhiteSpace(jwtIssuer)) missingConfiguration.Add("Jwt:Issuer");
if (string.IsNullOrWhiteSpace(jwtAudience)) missingConfiguration.Add("Jwt:Audience");
if (builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(builder.Configuration["SeedAdmin:Email"]))
    {
        missingConfiguration.Add("SeedAdmin:Email");
    }
    if (string.IsNullOrWhiteSpace(builder.Configuration["SeedAdmin:Password"]))
    {
        missingConfiguration.Add("SeedAdmin:Password");
    }
    if (string.IsNullOrWhiteSpace(builder.Configuration["SeedDemoUsers:Password"]))
    {
        missingConfiguration.Add("SeedDemoUsers:Password");
    }
}
if (missingConfiguration.Count > 0)
{
    throw new InvalidOperationException(
        $"Required configuration is missing or invalid: {string.Join(", ", missingConfiguration)}. Set Development values in User Secrets (run setup-borahae.ps1) or configure secure Production environment variables.");
}
var validConnectionString = connectionString!;
var validJwtKey = jwtKey!;
var validJwtIssuer = jwtIssuer!;
var validJwtAudience = jwtAudience!;

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(validConnectionString));
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = validJwtIssuer,
            ValidateAudience = true,
            ValidAudience = validJwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(validJwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role,
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var sessionIdValue = context.Principal?.FindFirstValue(JwtTokenService.SessionIdClaimType);
                if (string.IsNullOrEmpty(userId) || !int.TryParse(sessionIdValue, out var sessionId))
                {
                    context.Fail("The access token is not bound to a valid session.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var sessionIsActive = await db.RefreshTokens.AsNoTracking().AnyAsync(
                    token => token.Id == sessionId
                        && token.UserId == userId
                        && token.RevokedAt == null
                        && token.ExpiresAt > DateTime.UtcNow
                        && token.User.IsActive,
                    context.HttpContext.RequestAborted);
                if (!sessionIsActive)
                {
                    context.Fail("The access token session is no longer active.");
                }
            },
        };
    });

var frontendOrigins = builder.Configuration.GetSection("FrontendOrigins").Get<string[]>()
    ?? ["http://localhost:4200", "http://127.0.0.1:4200"];
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(frontendOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<BORahaeHub.API.Services.SaleService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.ParameterLocation.Header,
    });
    options.AddSecurityRequirement(document => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", document)] = [],
    });
});

var app = builder.Build();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    try
    {
        await DbSeeder.InitializeAsync(db, roles, users, app.Configuration);
    }
    catch (SqlException exception)
    {
        app.Logger.LogCritical(
            "SQL Server database initialization failed with SQL error {SqlErrorNumber}. Verify the SQL Server service, database access, migrations, and seed data.",
            exception.Number);
        throw new InvalidOperationException(
            "Database initialization failed. Verify SQL Server is running and ConnectionStrings:Default points to an accessible database.");
    }
}
app.MapControllers();
app.MapGet("/api/health", async (ApplicationDbContext db, CancellationToken cancellationToken) =>
{
    var databaseConnected = await db.Database.CanConnectAsync(cancellationToken);
    return databaseConnected
        ? Results.Ok(new { status = "ok", database = "connected" })
        : Results.Json(new { status = "degraded", database = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();
app.Run();

public partial class Program { }
