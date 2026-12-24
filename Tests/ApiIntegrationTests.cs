using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FloStockSalesAPI.Tests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection =
        new("Data Source=:memory:");

    public CustomWebApplicationFactory()
    {
        _connection.Open();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<FloDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<FloDbContext>();
            services.AddSingleton(_connection);
            services.AddDbContext<FloDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await _connection.CloseAsync();
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }
}

public class ApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Restocking_existing_variant_updates_one_record()
    {
        await ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        db.Products.Add(new Product
        {
            Name = "samba", Brand = "adidas", Category = "ayakkabi",
            Size = "42", Price = 5000, Stock = 100
        });
        await db.SaveChangesAsync();

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/products", new
        {
            name = "samba",
            brand = "adidas",
            category = "ayakkabi",
            size = "42",
            price = 5000,
            stock = 5
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var dbCheck = _factory.Services.CreateScope();
        var check = dbCheck.ServiceProvider.GetRequiredService<FloDbContext>();
        Assert.Single(check.Products);
        Assert.Equal(105, (await check.Products.SingleAsync()).Stock);
    }

    [Fact]
    public async Task Sale_with_insufficient_stock_returns_bad_request_and_does_not_change_stock()
    {
        await ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        db.Products.Add(new Product
        {
            Name = "airmax", Brand = "nike", Category = "ayakkabi",
            Size = "42", Price = 3000, Stock = 2
        });
        await db.SaveChangesAsync();

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/sales", new
        {
            name = "airmax",
            brand = "nike",
            category = "ayakkabi",
            size = "42",
            price = 3000,
            quantity = 3,
            date = DateTime.UtcNow
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var dbCheck = _factory.Services.CreateScope();
        var check = dbCheck.ServiceProvider.GetRequiredService<FloDbContext>();
        Assert.Equal(2, (await check.Products.SingleAsync()).Stock);
    }

    [Fact]
    public async Task Successful_sale_decreases_stock_and_creates_sale()
    {
        await ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        db.Products.Add(new Product
        {
            Name = "airmax", Brand = "nike", Category = "ayakkabi",
            Size = "42", Price = 3000, Stock = 10
        });
        await db.SaveChangesAsync();

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/sales", new
        {
            name = "airmax",
            brand = "nike",
            category = "ayakkabi",
            size = "42",
            price = 3000,
            quantity = 3,
            date = DateTime.UtcNow
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var dbCheck = _factory.Services.CreateScope();
        var check = dbCheck.ServiceProvider.GetRequiredService<FloDbContext>();
        Assert.Equal(7, (await check.Products.SingleAsync()).Stock);
        Assert.Single(check.Sales);
    }

    [Fact]
    public async Task Deleted_product_is_not_in_top_sales_reports()
    {
        await ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        db.Products.AddRange(
            new Product { Name = "active", Brand = "activebrand", Category = "activecat", Size = "42", Price = 100, Stock = 10 },
            new Product { Name = "deleted", Brand = "deletedbrand", Category = "deletedcat", Size = "42", Price = 200, Stock = 10 });
        db.Sales.AddRange(
            new Sale { Name = "active", Brand = "activebrand", Category = "activecat", Size = "42", Price = 100, Quantity = 4, Date = DateTime.UtcNow },
            new Sale { Name = "deleted", Brand = "deletedbrand", Category = "deletedcat", Size = "42", Price = 200, Quantity = 99, Date = DateTime.UtcNow });
        await db.SaveChangesAsync();

        using var client = _factory.CreateClient();
        var deleted = await db.Products.SingleAsync(p => p.Name == "deleted");
        var deleteResponse = await client.DeleteAsync($"/products/{deleted.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var productsReportResponse = await client.GetAsync("/top-selling-products");
        var productsReport = await productsReportResponse.Content.ReadFromJsonAsync<JsonElement>();
        var productNames = productsReport.EnumerateArray().Select(x => x.GetProperty("name").GetString()).ToList();
        Assert.Contains("active", productNames);
        Assert.DoesNotContain("deleted", productNames);
    }

    private async Task ResetDatabaseAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FloDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }
}
