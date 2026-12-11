using BORahaeHub.API.Authorization;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using BORahaeHub.API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Data;

public static class DbSeeder
{
    private static readonly (string Name, string Category, decimal Price)[] AdditionalProducts =
    [
        ("BTS Wings Tour Photo Set", "Photocard", 85000m),
        ("Purple Ocean Lightstick Strap", "Lightstick", 145000m),
        ("Love Yourself Album Collection", "Album", 625000m),
        ("TinyTAN Character Keychain", "Accessories", 175000m),
        ("Map of the Soul Tour T-Shirt", "Clothing", 325000m),
        ("BTS Memories 2024 Photo Book", "Official Merchandise", 485000m),
        ("Butter Concept Photo Cards", "Photocard", 110000m),
        ("ARMY Bomb Protective Case", "Lightstick", 195000m),
        ("BE Essential Edition Album", "Album", 390000m),
        ("BT21 Plush Doll Set", "Accessories", 520000m),
        ("Permission to Dance Cap", "Clothing", 285000m),
        ("BTS Season's Greetings Desk Calendar", "Official Merchandise", 310000m),
        ("Dynamite Retro Photo Card", "Photocard", 95000m),
        ("BTS Official Lightstick Pouch", "Lightstick", 235000m),
        ("Love Yourself Tear Album", "Album", 545000m),
        ("BT21 Acrylic Stand Collection", "Accessories", 155000m),
        ("BTS Logo Pullover Hoodie", "Clothing", 720000m),
        ("BTS World Tour Slogan Towel", "Official Merchandise", 205000m),
        ("Proof Collector's Edition Photo Card", "Photocard", 135000m),
        ("ARMY Bomb Display Stand", "Lightstick", 265000m),
        ("You Never Walk Alone Album", "Album", 475000m),
        ("BT21 Canvas Tote Bag", "Accessories", 220000m),
        ("BTS Vintage Logo Sweatshirt", "Clothing", 590000m),
        ("BTS Memories Photo Binder", "Official Merchandise", 350000m),
        ("Jimin Face Concept Photo Card", "Photocard", 105000m),
        ("BTS Lightstick Dust Cover", "Lightstick", 125000m),
        ("Dark & Wild Album", "Album", 430000m),
        ("BT21 Enamel Pin Set", "Accessories", 165000m),
        ("BTS World Tour Zip Jacket", "Clothing", 810000m),
        ("BTS Official Logo Badge Set", "Official Merchandise", 180000m),
    ];

    private static readonly (string Name, string StageName, string Position, string Description)[] SampleMembers =
    [
        ("Kim Namjoon", "RM", "Leader · Rapper", "BTS leader and rapper, also known for his songwriting and solo work."),
        ("Kim Seokjin", "Jin", "Vocalist", "BTS vocalist known for his warm tone and confident stage presence."),
        ("Min Yoongi", "SUGA", "Rapper · Producer", "BTS rapper and producer with a thoughtful, distinctive musical style."),
        ("Jung Hoseok", "j-hope", "Rapper · Dancer", "BTS rapper and dancer recognized for his energetic performances."),
        ("Park Jimin", "Jimin", "Vocalist · Dancer", "BTS vocalist and dancer known for expressive performances."),
        ("Kim Taehyung", "V", "Vocalist", "BTS vocalist with a distinctive voice and creative interests."),
        ("Jeon Jungkook", "Jung Kook", "Vocalist · Performer", "BTS vocalist and performer, and the group's youngest member."),
    ];

    private static readonly (
        string Title,
        string Description,
        DateTime ReleaseDate,
        (string Title, string? Duration)[] Tracks)[] SampleAlbums =
    [
        ("Dark & Wild", "BTS studio album released in 2014. Selected track titles are shown.", new DateTime(2014, 8, 19),
            [("Danger", null), ("War of Hormone", null), ("Let Me Know", null)]),
        ("Wings", "BTS studio album released in 2016. Selected track titles are shown.", new DateTime(2016, 10, 10),
            [("Blood Sweat & Tears", null), ("2! 3!", null), ("Lost", null)]),
        ("Love Yourself: Tear", "BTS studio album released in 2018. Selected track titles are shown.", new DateTime(2018, 5, 18),
            [("Fake Love", null), ("The Truth Untold", null), ("134340", null)]),
        ("Map of the Soul: 7", "BTS studio album released in 2020. Selected track titles are shown.", new DateTime(2020, 2, 21),
            [("Black Swan", null), ("ON", null), ("00:00 (Zero O'Clock)", null)]),
        ("BE", "BTS album released in 2020. Selected track titles are shown.", new DateTime(2020, 11, 20),
            [("Life Goes On", null), ("Blue & Grey", null), ("Telepathy", null)]),
        ("Proof", "BTS anthology album released in 2022. Selected track titles are shown.", new DateTime(2022, 6, 10),
            [("Yet To Come", null), ("Run BTS", null), ("For Youth", null)]),
    ];

    private static readonly (
        string Name,
        string City,
        string Area,
        DateOnly CheckIn,
        DateOnly CheckOut,
        int Capacity,
        decimal Price,
        string Contact)[] SampleStays =
    [
        ("Purple House Jakarta (Sample)", "Jakarta", "Sample area, Central Jakarta", new DateOnly(2027, 3, 12), new DateOnly(2027, 3, 15), 4, 450000m, "jakarta.host@example.com"),
        ("Borahae Bandung Stay (Sample)", "Bandung", "Sample area, Dago", new DateOnly(2027, 4, 4), new DateOnly(2027, 4, 7), 3, 380000m, "bandung.host@example.com"),
        ("ARMY Base Surabaya (Sample)", "Surabaya", "Sample area, Central Surabaya", new DateOnly(2027, 4, 20), new DateOnly(2027, 4, 23), 5, 420000m, "surabaya.host@example.com"),
        ("Purple Stay Yogyakarta (Sample)", "Yogyakarta", "Sample area, Malioboro", new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 4), 2, 325000m, "yogyakarta.host@example.com"),
        ("Busan Purple Wave Stay (Sample)", "Busan", "Sample area, Haeundae", new DateOnly(2027, 5, 15), new DateOnly(2027, 5, 18), 4, 510000m, "busan.host@example.com"),
        ("Seoul Borahae Home (Sample)", "Seoul", "Sample area, Mapo", new DateOnly(2027, 6, 8), new DateOnly(2027, 6, 11), 3, 560000m, "seoul.host@example.com"),
    ];

    private static readonly (
        string UserEmail,
        string Title,
        string Category,
        string Description,
        bool IsCompleted,
        int DueInDays)[] SampleTodos =
    [
        ("sinta.maharani@example.com", "Prepare a concert banner", "Fan Project", "Draft the banner idea and collect feedback from the community.", false, 14),
        ("dimas.pratama@example.com", "Coordinate the ARIRANG streaming schedule", "Streaming", "Share a sample schedule and playlist checklist with the group.", false, 10),
        ("ayu.larasati@example.com", "Confirm the fan gathering checklist", "Gathering", "Review the venue notes, attendee list, and event-day supplies.", false, 21),
        ("nanda.putri@example.com", "Plan a birthday support project", "Birthday", "Collect community ideas and summarize the project options.", true, -2),
        ("rafi.hidayat@example.com", "Prepare a concert travel checklist", "Concert", "List transport, essentials, and meetup details for attendees.", false, 30),
        ("keisha.amalia@example.com", "Collect fan project volunteer responses", "Fan Project", "Check volunteer availability and assign follow-up tasks.", false, 7),
        ("bima.saputra@example.com", "Review the streaming guide", "Streaming", "Proofread the community guide and confirm its links.", true, -1),
        ("citra.wulandari@example.com", "Draft a meetup announcement", "Gathering", "Write a short event announcement for the community board.", false, 18),
    ];

    public static async Task InitializeAsync(
        ApplicationDbContext db,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        foreach (var roleName in new[] { "Admin", "Editor", "Viewer" })
        {
            if (await roleManager.RoleExistsAsync(roleName)) continue;
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(result, $"Could not create role {roleName}.");
        }

        foreach (var permission in PermissionCatalog.All)
        {
            if (!await db.Permissions.AnyAsync(item => item.Key == permission.Key, cancellationToken))
            {
                db.Permissions.Add(new Permission { Key = permission.Key, Description = permission.Value });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        foreach (var roleName in new[] { "Admin", "Editor", "Viewer" })
        {
            var role = await roleManager.FindByNameAsync(roleName)
                ?? throw new InvalidOperationException($"Role {roleName} was not created.");
            IEnumerable<string> allowed = roleName switch
            {
                "Admin" => PermissionCatalog.All.Keys,
                "Editor" => PermissionCatalog.Editor,
                _ => PermissionCatalog.Viewer,
            };
            var roleHasConfiguredPermissions = await db.RolePermissions.AnyAsync(
                item => item.RoleId == role.Id,
                cancellationToken);
            if (roleHasConfiguredPermissions) continue;

            foreach (var key in allowed)
            {
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionKey = key });
            }
        }

        await MigrateDefaultViewerPermissionsAsync(db, roleManager, cancellationToken);

        var seedMenus = !await db.Menus.AnyAsync(cancellationToken);
        if (seedMenus)
        {
            db.Menus.AddRange(
                new MenuItem { Id = 1, Name = "Dashboard", Route = "/dashboard", Icon = "bi-grid-1x2", SortOrder = 1, PermissionKey = "dashboard.view" },
                new MenuItem { Id = 2, Name = "Todos", Route = "/todos", Icon = "bi-check2-square", SortOrder = 2, PermissionKey = "todos.view" },
                new MenuItem { Id = 3, Name = "Products", Route = "/products", Icon = "bi-box-seam", SortOrder = 3, PermissionKey = "products.view" },
                new MenuItem { Id = 4, Name = "Sales", Route = "/sales", Icon = "bi-cart3", SortOrder = 4, PermissionKey = "sales.view" },
                new MenuItem { Id = 41, Name = "Sales History", Route = "/sales/history", Icon = "bi-clock-history", ParentId = 4, SortOrder = 1, PermissionKey = "sales.view" },
                new MenuItem { Id = 5, Name = "Admin", Route = "/admin/users", Icon = "bi-gear", SortOrder = 5 },
                new MenuItem { Id = 51, Name = "Users", Route = "/admin/users", Icon = "bi-people", ParentId = 5, SortOrder = 1, PermissionKey = "users.view" },
                new MenuItem { Id = 52, Name = "Menus", Route = "/admin/menus", Icon = "bi-list-nested", ParentId = 5, SortOrder = 2, PermissionKey = "menus.view" },
                new MenuItem { Id = 53, Name = "Privileges", Route = "/admin/privileges", Icon = "bi-shield-lock", ParentId = 5, SortOrder = 3, PermissionKey = "privileges.view" },
                new MenuItem { Id = 6, Name = "BTS Members", Route = "/members", Icon = "bi-people-fill", SortOrder = 6, PermissionKey = "members.view" },
                new MenuItem { Id = 7, Name = "ARIRANG Album", Route = "/album", Icon = "bi-music-note-list", SortOrder = 7, PermissionKey = "albums.view" },
                new MenuItem { Id = 8, Name = "ARMY Stay Sharing", Route = "/stay-sharing", Icon = "bi-house-heart", SortOrder = 8, PermissionKey = "stay-sharing.view" },
                new MenuItem { Id = 9, Name = "Custom Menu", Route = "/custom/9001", Icon = "bi-stars", SortOrder = 9, PermissionKey = "dashboard.view" });
        }

        if (seedMenus)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            var identityInsertEnabled = false;
            try
            {
                await db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[Menus] ON", cancellationToken);
                identityInsertEnabled = true;
                await db.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                if (identityInsertEnabled)
                {
                    await db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[Menus] OFF", cancellationToken);
                }
                await db.Database.CloseConnectionAsync();
            }
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        await SeedProductsAsync(db, cancellationToken);
        await SeedMembersAsync(db, cancellationToken);
        await SeedAlbumsAsync(db, cancellationToken);
        await SeedAdminAsync(userManager, configuration);
        await SeedDemoCustomersAsync(db, userManager, configuration, cancellationToken);
    }

    private static async Task SeedMembersAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        foreach (var sample in SampleMembers)
        {
            if (await db.Members.AnyAsync(member => member.StageName == sample.StageName, cancellationToken))
            {
                continue;
            }

            db.Members.Add(new BtsMember
            {
                Name = sample.Name,
                StageName = sample.StageName,
                Position = sample.Position,
                Description = sample.Description,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedAlbumsAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        foreach (var sample in SampleAlbums)
        {
            if (await db.Albums.AnyAsync(album => album.Title == sample.Title, cancellationToken))
            {
                continue;
            }

            db.Albums.Add(new Album
            {
                Title = sample.Title,
                Description = sample.Description,
                ReleaseDate = sample.ReleaseDate,
                Tracks = sample.Tracks.Select((track, index) => new AlbumTrack
                {
                    TrackNumber = index + 1,
                    Title = track.Title,
                    Duration = track.Duration,
                }).ToList(),
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task MigrateDefaultViewerPermissionsAsync(
        ApplicationDbContext db,
        RoleManager<IdentityRole> roleManager,
        CancellationToken cancellationToken)
    {
        var viewerRole = await roleManager.FindByNameAsync("Viewer")
            ?? throw new InvalidOperationException("The Viewer role was not created.");
        var existing = await db.RolePermissions
            .Where(item => item.RoleId == viewerRole.Id)
            .ToListAsync(cancellationToken);
        if (!PermissionCatalog.IsKnownDefaultViewerPermissionSet(existing.Select(item => item.PermissionKey)))
        {
            return;
        }

        var userIds = await db.UserRoles
            .Where(item => item.RoleId == viewerRole.Id)
            .Select(item => item.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existingKeys = existing.Select(item => item.PermissionKey).ToHashSet(StringComparer.Ordinal);
        db.RolePermissions.RemoveRange(existing.Where(item => !PermissionCatalog.Viewer.Contains(item.PermissionKey)));
        db.RolePermissions.AddRange(PermissionCatalog.Viewer
            .Where(key => !existingKeys.Contains(key))
            .Select(key => new RolePermission { RoleId = viewerRole.Id, PermissionKey = key }));
        await db.SaveChangesAsync(cancellationToken);
        if (userIds.Length > 0)
        {
            await db.RefreshTokens
                .Where(token => userIds.Contains(token.UserId) && token.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.RevokedAt, DateTime.UtcNow),
                    cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task SeedProductsAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var seedProducts = new List<Product>
        {
            new Product { Name = "ARMY Bomb Ver 4 SE", Description = "Official BTS ARMY Bomb special edition lightstick.", Category = "Lightstick", Brand = "BIGHIT MUSIC", Price = 1200000m, Stock = 125, ImageUrl = "https://shopee.co.id/LIGHTSTICK-BTS-OFFICIAL-VER-4-SE-SPECIAL-EDITION-ARMY-BOMB-VERSI-4-i.545323754.17690472872" },
            new Product { Name = "Map Of The Soul 7", Description = "BTS album Map of the Soul: 7.", Category = "Album", Brand = "BIGHIT MUSIC", Price = 700000m, Stock = 24, ImageUrl = "https://shopee.co.id/BTS-MAP-OF-THE-SOUL-7-ALBUM-BTS-MOTS-7-i.50727502.9052829511" },
            new Product { Name = "ARIRANG Album Weverse Ver.", Description = "ARIRANG album collectible edition.", Category = "Album", Brand = "HYBE", Price = 850000m, Stock = 18 },
            new Product { Name = "Jungkook Golden Photocard", Description = "Official-style BTS Golden concept photocard.", Category = "Photocard", Brand = "BIGHIT MUSIC", Price = 125000m, Stock = 50 },
            new Product { Name = "Permission to Dance Hoodie", Description = "Purple community-inspired Permission to Dance hoodie.", Category = "Clothing", Brand = "BTS Official", Price = 675000m, Stock = 12 },
        };
        seedProducts.AddRange(AdditionalProducts.Select(product => new Product
        {
            Name = product.Name,
            Description = $"Development sample merchandise: {product.Name}.",
            Category = product.Category,
            Brand = "BTS Official",
            Price = product.Price,
            Stock = 100,
        }));

        foreach (var seedProduct in seedProducts)
        {
            if (!await db.Products.AnyAsync(
                product => product.Name == seedProduct.Name,
                cancellationToken))
            {
                db.Products.Add(seedProduct);
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password)) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set both SeedAdmin:Email and SeedAdmin:Password, or leave both unset.");
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!existing.IsActive || !await userManager.IsInRoleAsync(existing, "Admin"))
            {
                throw new InvalidOperationException(
                    "The configured seed administrator already exists but is not an active Admin. No existing account was changed.");
            }
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "BORahae Hub Admin",
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        var createResult = await userManager.CreateAsync(user, password);
        EnsureSucceeded(createResult, "Could not create the configured seed administrator.");
        var roleResult = await userManager.AddToRoleAsync(user, "Admin");
        EnsureSucceeded(roleResult, "Could not assign the Admin role to the seed administrator.");
    }

    private static async Task SeedDemoCustomersAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var password = configuration["SeedDemoUsers:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set SeedDemoUsers:Password in User Secrets before starting the Development API.");
        }

        var customers = new (string Email, string FullName)[]
        {
            ("sinta.maharani@example.com", "Sinta Maharani"),
            ("dimas.pratama@example.com", "Dimas Pratama"),
            ("ayu.larasati@example.com", "Ayu Larasati"),
            ("nanda.putri@example.com", "Nanda Putri"),
            ("rafi.hidayat@example.com", "Rafi Hidayat"),
            ("keisha.amalia@example.com", "Keisha Amalia"),
            ("bima.saputra@example.com", "Bima Saputra"),
            ("citra.wulandari@example.com", "Citra Wulandari"),
        };
        var usersByEmail = new Dictionary<string, ApplicationUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var (email, fullName) in customers)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                };
                var createResult = await userManager.CreateAsync(user, password);
                EnsureSucceeded(createResult, $"Could not create demo customer {email}.");
                var roleResult = await userManager.AddToRoleAsync(user, "Viewer");
                EnsureSucceeded(roleResult, $"Could not assign the Viewer role to demo customer {email}.");
            }
            else if (!user.IsActive || !await userManager.IsInRoleAsync(user, "Viewer"))
            {
                throw new InvalidOperationException(
                    $"Demo customer email {email} already belongs to an inactive or non-Viewer account. No existing account was changed.");
            }
            usersByEmail.Add(email, user);
        }

        var productIds = await db.Products.AsNoTracking()
            .Where(product => product.IsActive)
            .ToDictionaryAsync(product => product.Name, product => product.Id, cancellationToken);
        var productNameByKey = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["lightstick"] = "ARMY Bomb Ver 4 SE",
            ["mots7"] = "Map Of The Soul 7",
            ["arirang"] = "ARIRANG Album Weverse Ver.",
            ["photocard"] = "Jungkook Golden Photocard",
            ["hoodie"] = "Permission to Dance Hoodie",
        };
        var orders = new (int CustomerIndex, (string ProductKey, int Quantity)[] Items)[]
        {
            (0, [("lightstick", 1)]),
            (1, [("mots7", 1), ("photocard", 2)]),
            (2, [("hoodie", 1)]),
            (3, [("photocard", 2), ("arirang", 1)]),
            (4, [("lightstick", 2), ("mots7", 1)]),
            (5, [("arirang", 1), ("hoodie", 1)]),
            (6, [("photocard", 3), ("lightstick", 1)]),
            (7, [("mots7", 2), ("photocard", 1)]),
            (0, [("lightstick", 1), ("photocard", 1)]),
            (1, [("mots7", 1), ("arirang", 1)]),
            (2, [("hoodie", 1), ("photocard", 1)]),
            (3, [("lightstick", 1), ("mots7", 1)]),
            (4, [("photocard", 1), ("arirang", 1)]),
            (5, [("lightstick", 1), ("hoodie", 1)]),
            (6, [("mots7", 1), ("photocard", 1)]),
            (7, [("arirang", 1), ("lightstick", 1)]),
        };
        var sales = new SaleService(db);
        for (var index = 0; index < orders.Length; index++)
        {
            var (customerIndex, items) = orders[index];
            var email = customers[customerIndex].Email;
            var user = usersByEmail[email];
            var note = $"Development sample order {index + 1:00}";
            if (await db.Sales.AnyAsync(
                sale => sale.UserId == user.Id && sale.Notes == note,
                cancellationToken))
            {
                continue;
            }

            var requestedItems = items.Select(item =>
            {
                var productName = productNameByKey[item.ProductKey];
                if (!productIds.TryGetValue(productName, out var productId))
                {
                    throw new InvalidOperationException($"The seeded product {productName} is missing or inactive.");
                }
                return new SaleItemRequest(productId, item.Quantity);
            }).ToArray();
            var result = await sales.CreateAsync(
                new SaveSaleRequest(user.FullName, requestedItems, "Paid", note),
                user.Id,
                cancellationToken);
            if (result.Error is not null)
            {
                throw new InvalidOperationException($"Could not create development sample order {index + 1:00}: {result.Error}");
            }
        }

        for (var index = 0; index < AdditionalProducts.Length; index++)
        {
            var customer = customers[index % customers.Length];
            var user = usersByEmail[customer.Email];
            var note = $"Development additional sample order {index + 1:00}";
            if (await db.Sales.AnyAsync(
                sale => sale.UserId == user.Id && sale.Notes == note,
                cancellationToken))
            {
                continue;
            }

            var productName = AdditionalProducts[index].Name;
            if (!productIds.TryGetValue(productName, out var productId))
            {
                throw new InvalidOperationException($"The seeded product {productName} is missing or inactive.");
            }

            var result = await sales.CreateAsync(
                new SaveSaleRequest(
                    user.FullName,
                    [new SaleItemRequest(productId, 1 + index % 3)],
                    "Paid",
                    note),
                user.Id,
                cancellationToken);
            if (result.Error is not null)
            {
                throw new InvalidOperationException($"Could not create development sample order {index + 1:00}: {result.Error}");
            }
        }

        await SeedStaySharingsAsync(db, usersByEmail[customers[0].Email].Id, cancellationToken);
        await SeedDemoTodosAsync(db, usersByEmail, cancellationToken);
    }

    private static async Task SeedStaySharingsAsync(
        ApplicationDbContext db,
        string userId,
        CancellationToken cancellationToken)
    {
        foreach (var sample in SampleStays)
        {
            if (await db.StaySharings.AnyAsync(stay => stay.Title == sample.Name, cancellationToken))
            {
                continue;
            }

            db.StaySharings.Add(new StaySharing
            {
                UserId = userId,
                Title = sample.Name,
                City = sample.City,
                Address = sample.Area,
                CheckInDate = sample.CheckIn,
                CheckOutDate = sample.CheckOut,
                Capacity = sample.Capacity,
                Price = sample.Price,
                Description = "Contoh listing komunitas untuk demonstrasi. Bukan reservasi nyata.",
                ContactInformation = sample.Contact,
                AvailabilityStatus = "Available",
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedDemoTodosAsync(
        ApplicationDbContext db,
        IReadOnlyDictionary<string, ApplicationUser> usersByEmail,
        CancellationToken cancellationToken)
    {
        foreach (var sample in SampleTodos)
        {
            var user = usersByEmail[sample.UserEmail];
            if (await db.Todos.AnyAsync(
                todo => todo.UserId == user.Id && todo.Title == sample.Title,
                cancellationToken))
            {
                continue;
            }

            db.Todos.Add(new ArmyTodo
            {
                UserId = user.Id,
                Title = sample.Title,
                Category = sample.Category,
                Description = sample.Description,
                IsCompleted = sample.IsCompleted,
                DueDate = DateTime.UtcNow.Date.AddDays(sample.DueInDays),
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
