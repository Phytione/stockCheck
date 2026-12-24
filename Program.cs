using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using System.Linq;

// -------------------- Builder --------------------
var builder = WebApplication.CreateBuilder(args);

// -------------------- Services --------------------
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<FloDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
}

builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredUniqueChars = 4;
    })
    .AddEntityFrameworkStores<FloDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.LoginPath = "/auth/login";
    options.AccessDeniedPath = "/auth/forbidden";
});

builder.Services.AddAuthorization(options =>
{
    if (builder.Environment.IsEnvironment("Testing"))
    {
        options.AddPolicy("Viewer", policy => policy.RequireAssertion(_ => true));
        options.AddPolicy("Sales", policy => policy.RequireAssertion(_ => true));
        options.AddPolicy("Admin", policy => policy.RequireAssertion(_ => true));
    }
    else
    {
        options.AddPolicy("Viewer", policy => policy.RequireRole("Admin", "Sales", "Viewer"));
        options.AddPolicy("Sales", policy => policy.RequireRole("Admin", "Sales"));
        options.AddPolicy("Admin", policy => policy.RequireRole("Admin"));
        options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
    }
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

// -------------------- CORS --------------------
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.SetIsOriginAllowed(origin =>
            {
                var uri = new Uri(origin);
                return uri.Host == "localhost" ||
                       uri.Host == "127.0.0.1" ||
                       uri.Host.EndsWith(".app.github.dev", StringComparison.OrdinalIgnoreCase);
            })
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

// -------------------- Middleware --------------------
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapPost("/auth/login", async (
    LoginRequest request,
    SignInManager<IdentityUser> signInManager,
    UserManager<IdentityUser> userManager) =>
{
    var user = await userManager.FindByNameAsync(request.Username);
    if (user is null)
        return Results.Unauthorized();

    var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: request.RememberMe, lockoutOnFailure: true);
    return result.Succeeded
        ? Results.Ok(new { user.UserName })
        : Results.Unauthorized();
}).AllowAnonymous();

app.MapPost("/auth/logout", async (SignInManager<IdentityUser> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Ok();
}).AllowAnonymous();

app.MapGet("/auth/me", async (
    Microsoft.AspNetCore.Http.HttpContext httpContext,
    UserManager<IdentityUser> userManager) =>
{
    if (httpContext.User.Identity?.IsAuthenticated != true)
        return Results.Unauthorized();
    var user = await userManager.GetUserAsync(httpContext.User);
    if (user is null)
        return Results.Unauthorized();
    var roles = await userManager.GetRolesAsync(user);
    return Results.Ok(new { user.UserName, Roles = roles });
}).AllowAnonymous();

// -------------------- Minimal API Endpoints --------------------

// ----- Product Endpoints -----
app.MapGet("/products", async (FloDbContext db) =>
{
    return await db.Products.ToListAsync();
});

app.MapGet("/products/{id}", async (int id, FloDbContext db) =>
    await db.Products.FindAsync(id) is Product product ? Results.Ok(product) : Results.NotFound());

app.MapPost("/products", async (Product product, FloDbContext db) =>
{
    var validationError = ValidateProduct(product);
    if (validationError is not null) return validationError;

    NormalizeProduct(product);

    var matchingProducts = await db.Products
        .Where(p => p.Name == product.Name
                 && p.Brand == product.Brand
                 && p.Category == product.Category
                 && p.Size == product.Size
                 && p.Price == product.Price)
        .OrderBy(p => p.Id)
        .ToListAsync();

    if (matchingProducts.Count > 0)
    {
        var existing = matchingProducts[0];
        existing.Stock = matchingProducts.Sum(p => p.Stock) + product.Stock;
        db.Products.RemoveRange(matchingProducts.Skip(1));
        await db.SaveChangesAsync();
        return Results.Ok(existing);
    }

    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Created($"/products/{product.Id}", product);
}).RequireAuthorization("Admin");

app.MapPut("/products/{id}", async (int id, Product updatedProduct, FloDbContext db) =>
{
    var validationError = ValidateProduct(updatedProduct);
    if (validationError is not null) return validationError;

    var product = await db.Products.FindAsync(id);
    if (product == null) return Results.NotFound();

    NormalizeProduct(updatedProduct);
    product.Name = updatedProduct.Name;
    product.Brand = updatedProduct.Brand;
    product.Category = updatedProduct.Category;
    product.Size = updatedProduct.Size;
    product.Price = updatedProduct.Price;
    product.Stock = updatedProduct.Stock;

    await db.SaveChangesAsync();
    return Results.Ok(product);
}).RequireAuthorization("Admin");

app.MapDelete("/products/{id}", async (int id, FloDbContext db) =>
{
    var product = await db.Products.FindAsync(id);
    if (product == null) return Results.NotFound();

    db.Products.Remove(product);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization("Admin");

// ----- Sizes Endpoint (Dropdown için) -----
app.MapGet("/products/{productId}/sizes", async (int productId, FloDbContext db) =>
{
    var product = await db.Products.FindAsync(productId);
    if (product == null) return Results.NotFound();

    var sizes = await db.Products
        .Where(p => p.Name == product.Name
                 && p.Brand == product.Brand
                 && p.Category == product.Category
                 && p.Price == product.Price)
        .GroupBy(p => p.Size)
        .Select(g => new { Size = g.Key, Stock = g.Sum(p => p.Stock) })
        .ToListAsync();

    return Results.Ok(sizes);
});


// ----- Sale Endpoints -----
app.MapGet("/sales", async (FloDbContext db) => await db.Sales.ToListAsync());

app.MapGet("/sales/{id}", async (int id, FloDbContext db) =>
    await db.Sales.FindAsync(id) is Sale sale ? Results.Ok(sale) : Results.NotFound());

app.MapPost("/sales", async (Sale sale, FloDbContext db) =>
{
    var validationError = ValidateSale(sale);
    if (validationError is not null) return validationError;

    sale.Name = sale.Name.Trim().ToLower();
    sale.Brand = sale.Brand.Trim().ToLower();
    sale.Category = sale.Category.Trim().ToLower();
    sale.Size = sale.Size.Trim();
    if (sale.Date == default) sale.Date = DateTime.UtcNow;

    await using var transaction = await db.Database.BeginTransactionAsync();
    try
    {
        var matchingProducts = await db.Products
            .Where(p => p.Name == sale.Name
                     && p.Brand == sale.Brand
                     && p.Category == sale.Category
                     && p.Price == sale.Price
                     && p.Size == sale.Size)
            .OrderBy(p => p.Id)
            .ToListAsync();

        if (matchingProducts.Count == 0)
            return Results.NotFound("Seçilen ürün bilgisi veya bedeni bulunamadı.");

        var product = matchingProducts[0];
        if (matchingProducts.Count > 1)
        {
            product.Stock = matchingProducts.Sum(p => p.Stock);
            db.Products.RemoveRange(matchingProducts.Skip(1));
            await db.SaveChangesAsync();
        }
        if (product.Stock < sale.Quantity)
            return Results.BadRequest($"Yeterli stok yok! Mevcut stok: {product.Stock}");

        product.Stock -= sale.Quantity;
        db.Sales.Add(sale);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(sale);
    }
    catch (DbUpdateConcurrencyException)
    {
        await transaction.RollbackAsync();
        return Results.Conflict("Stok başka bir işlem tarafından değiştirildi. Lütfen tekrar deneyin.");
    }
}).RequireAuthorization("Sales");

// -------------------- NEW TOP SELLING ENDPOINTS --------------------

// ----- Top Selling Products Endpoint -----
app.MapGet("/top-selling-products", async (FloDbContext db) =>
{
    var activeProducts = await db.Products
        .Select(p => new { p.Name, p.Brand, p.Category })
        .Distinct()
        .ToListAsync();

    var sales = await db.Sales.ToListAsync();
    var topProducts = sales
        .Where(s => activeProducts.Any(p =>
            p.Name == s.Name &&
            p.Brand == s.Brand &&
            p.Category == s.Category))
        .GroupBy(s => new { s.Name, s.Brand, s.Category })
        .Select(g => new
        {
            Name = g.Key.Name,
            Brand = g.Key.Brand,
            Category = g.Key.Category,
            TotalQuantitySold = g.Sum(s => s.Quantity)
        })
        .OrderByDescending(x => x.TotalQuantitySold)
        .Take(10)
        .ToList();

    return Results.Ok(topProducts);
});

// ----- Top Selling Categories Endpoint -----
app.MapGet("/top-selling-categories", async (FloDbContext db) =>
{
    var activeCategories = await db.Products
        .Select(p => p.Category)
        .Distinct()
        .ToHashSetAsync();
    var topCategories = (await db.Sales.ToListAsync())
        .Where(s => activeCategories.Contains(s.Category))
        .GroupBy(s => s.Category)
        .Select(g => new
        {
            Category = g.Key,
            TotalQuantitySold = g.Sum(s => s.Quantity)
        })
        .OrderByDescending(x => x.TotalQuantitySold)
        .Take(10)
        .ToList();

    return Results.Ok(topCategories);
});

// ----- Top Selling Brands Endpoint -----
app.MapGet("/top-selling-brands", async (FloDbContext db) =>
{
    var activeBrands = await db.Products
        .Select(p => p.Brand)
        .Distinct()
        .ToHashSetAsync();
    var topBrands = (await db.Sales.ToListAsync())
        .Where(s => activeBrands.Contains(s.Brand))
        .GroupBy(s => s.Brand)
        .Select(g => new
        {
            Brand = g.Key,
            TotalQuantitySold = g.Sum(s => s.Quantity)
        })
        .OrderByDescending(x => x.TotalQuantitySold)
        .Take(10)
        .ToList();

    return Results.Ok(topBrands);
});

static IResult? ValidateProduct(Product product)
{
    if (string.IsNullOrWhiteSpace(product.Name) ||
        string.IsNullOrWhiteSpace(product.Brand) ||
        string.IsNullOrWhiteSpace(product.Category) ||
        string.IsNullOrWhiteSpace(product.Size))
        return Results.BadRequest("Ürün adı, marka, kategori ve beden boş olamaz.");
    if (product.Price <= 0) return Results.BadRequest("Ürün fiyatı 0'dan büyük olmalıdır.");
    if (product.Stock < 0) return Results.BadRequest("Stok miktarı negatif olamaz.");
    return null;
}

static void NormalizeProduct(Product product)
{
    product.Name = product.Name.Trim().ToLowerInvariant();
    product.Brand = product.Brand.Trim().ToLowerInvariant();
    product.Category = product.Category.Trim().ToLowerInvariant();
    product.Size = product.Size.Trim();
}

static IResult? ValidateSale(Sale sale)
{
    if (string.IsNullOrWhiteSpace(sale.Name) ||
        string.IsNullOrWhiteSpace(sale.Brand) ||
        string.IsNullOrWhiteSpace(sale.Category) ||
        string.IsNullOrWhiteSpace(sale.Size))
        return Results.BadRequest("Satış adı, marka, kategori ve beden boş olamaz.");
    if (sale.Price <= 0) return Results.BadRequest("Satış fiyatı 0'dan büyük olmalıdır.");
    if (sale.Quantity <= 0) return Results.BadRequest("Satış miktarı 0 veya negatif olamaz.");
    return null;
}

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
    await db.Database.MigrateAsync();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

    foreach (var role in new[] { "Admin", "Sales", "Viewer" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    var adminUsername = builder.Configuration["Identity:AdminUsername"] ?? "admin";
    var adminPassword = builder.Configuration["Identity:AdminPassword"] ?? "Admin123!";
    var adminEmail = builder.Configuration["Identity:AdminEmail"] ?? "admin@stockcheck.local";
    var admin = await userManager.FindByNameAsync(adminUsername);
    if (admin is null)
    {
        admin = new IdentityUser
        {
            UserName = adminUsername,
            Email = adminEmail,
            EmailConfirmed = true
        };
        var createResult = await userManager.CreateAsync(admin, adminPassword);
        if (!createResult.Succeeded)
            throw new InvalidOperationException(string.Join("; ", createResult.Errors.Select(e => e.Description)));
    }
    if (!await userManager.IsInRoleAsync(admin, "Admin"))
        await userManager.AddToRoleAsync(admin, "Admin");
}

// -------------------- Run App --------------------
app.Run();

// -------------------- DbContext --------------------
public class FloDbContext : IdentityDbContext<IdentityUser>
{
    public FloDbContext(DbContextOptions<FloDbContext> options) : base(options) { }
    public DbSet<Product> Products { get; set; }
    public DbSet<Sale> Sales { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Product>()
            .Property(p => p.Name)
            .HasMaxLength(200);
        modelBuilder.Entity<Product>()
            .Property(p => p.Brand)
            .HasMaxLength(200);
        modelBuilder.Entity<Product>()
            .Property(p => p.Category)
            .HasMaxLength(200);
        modelBuilder.Entity<Product>()
            .Property(p => p.Size)
            .HasMaxLength(50);
        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.Name, p.Brand, p.Category, p.Size, p.Price })
            .IsUnique();
        modelBuilder.Entity<Product>()
            .Property(p => p.Stock)
            .IsConcurrencyToken();
        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);
        modelBuilder.Entity<Sale>()
            .Property(s => s.Price)
            .HasPrecision(18, 2);
    }
}

// -------------------- Models --------------------
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class Sale
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Size { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime Date { get; set; }
}

public sealed record LoginRequest(string Username, string Password, bool RememberMe = false);

public partial class Program { }