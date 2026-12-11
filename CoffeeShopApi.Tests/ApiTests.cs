using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CoffeeShopApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CoffeeShopApi.Tests;

// Кожен тест отримує свою чисту базу в пам'яті
public class CoffeeApp : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseSetting("Admin:Username", "admin");
        builder.UseSetting("Admin:Password", "test-only");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CoffeeShopContext>>();
            services.AddDbContext<CoffeeShopContext>(o => o.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}

public class ApiTests : IDisposable
{
    private readonly CoffeeApp _app = new();
    private readonly HttpClient _client;

    public ApiTests() => _client = _app.CreateClient();

    public void Dispose() => _app.Dispose();

    private Task<HttpResponseMessage> Order(string name, params (int id, int qty)[] items) =>
        _client.PostAsJsonAsync("/api/orders", new
        {
            customerName = name,
            items = items.Select(i => new { productId = i.id, quantity = i.qty })
        });

    private Task<HttpResponseMessage> Login(string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { username = "admin", password });

    private async Task LoginAsAdmin()
    {
        var response = await Login("test-only");
        var token = (await Json(response)).GetProperty("token").GetString();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static object Tea(decimal price = 30, string name = "Чай", bool available = true) =>
        new { name, price, description = "Чорний", isAvailable = available };

    [Fact]
    public async Task Menu_ReturnsThreeProducts()
    {
        var menu = await _client.GetFromJsonAsync<JsonElement>("/api/products");
        Assert.Equal(3, menu.GetArrayLength());
    }

    [Fact]
    public async Task Order_TotalIsCalculatedByServer()
    {
        var response = await Order("Марко", (1, 2), (3, 1)); // 45 * 2 + 75
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(165m, (await Json(response)).GetProperty("totalAmount").GetDecimal());
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("А", 1)]
    [InlineData("Марко", 0)]
    [InlineData("Марко", 101)]
    [InlineData("Марко", -1)]
    public async Task Order_WithBadData_Returns400(string name, int quantity) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Order(name, (1, quantity))).StatusCode);

    [Fact]
    public async Task Order_WithEmptyCart_Returns400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Order("Марко")).StatusCode);

    [Fact]
    public async Task Order_WithUnknownProduct_Returns404AndSavesNothing()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Order("Марко", (1, 1), (99, 1))).StatusCode);
        await LoginAsAdmin();
        var orders = await _client.GetFromJsonAsync<JsonElement>("/api/orders");
        Assert.Equal(0, orders.GetArrayLength());
    }

    [Fact]
    public async Task Order_StatusIsPublicButWithoutName()
    {
        await Order("Марко", (1, 1));
        var text = await _client.GetStringAsync("/api/orders/1/status");
        Assert.Contains("New", text);
        Assert.DoesNotContain("customerName", text);
    }

    [Fact]
    public async Task Order_UnknownStatus_Returns404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/orders/5/status")).StatusCode);

    [Theory]
    [InlineData("GET", "/api/orders")]
    [InlineData("GET", "/api/products/all")]
    [InlineData("POST", "/api/products")]
    [InlineData("PUT", "/api/products/1")]
    [InlineData("PATCH", "/api/orders/1/status")]
    public async Task AdminMethods_WithoutLogin_Return401(string method, string url)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login("wrong")).StatusCode);

    [Fact]
    public async Task Login_SixthTry_Returns429()
    {
        for (var i = 0; i < 5; i++) await Login("wrong");
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Login("wrong")).StatusCode);
    }

    [Fact]
    public async Task Admin_ChangesOrderStatus()
    {
        await Order("Марко", (1, 1));
        await LoginAsAdmin();
        var response = await _client.PatchAsJsonAsync("/api/orders/1/status", "Completed");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Completed", await _client.GetStringAsync("/api/orders/1/status"));
    }

    [Fact]
    public async Task Admin_BadStatus_Returns400_MissingOrder_Returns404()
    {
        await LoginAsAdmin();
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PatchAsJsonAsync("/api/orders/1/status", "Abc")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PatchAsJsonAsync("/api/orders/1/status", "New")).StatusCode);
    }

    [Fact]
    public async Task Admin_AddsAndEditsProduct()
    {
        await LoginAsAdmin();
        Assert.Equal(HttpStatusCode.Created, (await _client.PostAsJsonAsync("/api/products", Tea())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync("/api/products/4", Tea(35))).StatusCode);
        var tea = await _client.GetFromJsonAsync<JsonElement>("/api/products/4");
        Assert.Equal(35m, tea.GetProperty("price").GetDecimal());
    }

    [Theory]
    [InlineData(-5, "Чай")]
    [InlineData(0, "Чай")]
    [InlineData(30, "")]
    public async Task Admin_BadProduct_Returns400(int price, string name)
    {
        await LoginAsAdmin();
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/products", Tea(price, name))).StatusCode);
    }

    [Fact]
    public async Task HiddenProduct_IsNotInMenuAndCannotBeOrdered()
    {
        await LoginAsAdmin();
        await _client.PutAsJsonAsync("/api/products/1", Tea(available: false));
        var menu = await _client.GetFromJsonAsync<JsonElement>("/api/products");
        Assert.Equal(2, menu.GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await Order("Марко", (1, 1))).StatusCode);
    }

    [Fact]
    public async Task SiteHealthAndSecurityHeadersWork()
    {
        Assert.Equal("Healthy", await _client.GetStringAsync("/health"));
        var page = await _client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("nosniff", page.Headers.GetValues("X-Content-Type-Options"));
    }
}
