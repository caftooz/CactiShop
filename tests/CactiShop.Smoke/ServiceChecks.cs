using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using CactiShop.Contracts.Auth;
using CactiShop.Desktop.Services;
using CactiShop.Desktop.Services.Api;
using CactiShop.Desktop.Services.Fake;

namespace CactiShop.Smoke;

internal static class ServiceChecks
{
    public static async Task RunAsync()
    {
        var session = new SessionService();
        using var http = new HttpClient(new SessionHandler()) { BaseAddress = new Uri("https://shop.test/") };
        var client = new ApiClient(http, session);
        var auth = new AuthService(client, session);
        await auth.LoginAsync("shopper", "test");
        Check(await new CartService(client).GetProductQuantity(1) == 2, "First protected request");
        try
        {
            await client.GetAsync<int>("denied");
            throw new InvalidOperationException("Expected 401");
        }
        catch (ApiException ex) when (ex.StatusCode == 401) { }
        Check(session.IsLoggedIn, "Session after a rejected request");
        auth.Logout();

        var catalog = new FakeCatalogService();
        var cart = new FakeCartService(session, catalog);
        var orders = new FakeOrderService(catalog, cart, session);
        var favorites = new FavoriteService(session);
        var offline = new FakeAuthService(session);
        await offline.LoginAsync("user", "user");
        await favorites.ToggleAsync(1);
        await cart.SetProductQuantity(1, 2);
        var id = await orders.CreateOrderAsync(new(1, null, [new(1, 2)]));
        Check((await orders.GetUserOrdersAsync()).Single().Id == id, "Order history");
        Check((await cart.GetQuantitiesAsync()).Count == 0, "Checkout clears cart");
        await cart.SetProductQuantity(2, 1);
        offline.Logout();
        await offline.LoginAsync("admin", "admin");
        Check((await orders.GetUserOrdersAsync()).Count == 0, "Order ownership");
        Check(!favorites.Contains(1) && (await cart.GetQuantitiesAsync()).Count == 0, "Account isolation");
        var admin = new FakeAdminService(catalog, orders);
        Check((await admin.GetAllOrdersAsync()).Single().Id == id, "Admin order list");
        await admin.CreateCategoryAsync(new("  Новая категория  "));
        Check((await catalog.GetCategoriesAsync()).Any(category => category.Name == "Новая категория"), "New category");
        var duplicateRejected = false;
        try
        {
            await admin.CreateCategoryAsync(new("новая категория"));
        }
        catch (InvalidOperationException)
        {
            duplicateRejected = true;
        }

        Check(duplicateRejected, "Duplicate category was accepted");
        offline.Logout();
        await offline.LoginAsync("user", "user");
        Check(favorites.Contains(1) && await cart.GetProductQuantity(2) == 1, "Account switch");
    }

    private static void Check(bool success, string scenario)
    {
        if (!success) throw new InvalidOperationException(scenario);
    }

    private sealed class SessionHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath == "/api/auth/login")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new AuthResponseDto(new("shopper", UserRole.User), "test-token"))
                });

            Check(request.Headers.Authorization?.ToString() == "Bearer test-token", "Bearer header");
            var response = request.RequestUri.AbsolutePath == "/api/cart/1"
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(2) }
                : new HttpResponseMessage(HttpStatusCode.Unauthorized);
            return Task.FromResult(response);
        }
    }
}
