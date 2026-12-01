using System.Windows.Controls;
using CactiShop.Desktop;
using CactiShop.Desktop.ViewModels;
using CactiShop.Desktop.Views;

namespace CactiShop.Smoke;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Task.Run(ServiceChecks.RunAsync).GetAwaiter().GetResult();
        var app = new App();
        app.InitializeComponent();
        app.Startup += async (_, _) =>
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                while (app.MainWindow?.DataContext is not MainViewModel main ||
                       main.NavigationService.CurrentPage is not CatalogViewModel { IsLoaded: true })
                    await Task.Delay(50, timeout.Token);

                await CheckMenuAsync((MainViewModel)app.MainWindow.DataContext);
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    private static async Task CheckMenuAsync(MainViewModel main)
    {
        UserControl[] views = [new CartView(), new AdminView(), new FavoritesView(), new ProfileView(), new OrdersView()];
        if (views.Any(view => view.Content is null))
            throw new InvalidOperationException("A menu page did not initialize its XAML.");

        await main.SignInCommand.ExecuteAsync(null);
        var login = Page<LoginViewModel>(main);
        login.Login = login.Password = "admin";
        await login.SignInCommand.ExecuteAsync(null);

        var product = Page<CatalogViewModel>(main).Products.First();
        await product.IncreaseQuantityCommand.ExecuteAsync(null);
        product.ToggleFavoriteCommand.Execute(null);

        await main.OpenFavoritesCommand.ExecuteAsync(null);
        if (Page<FavoritesViewModel>(main).Products.Single().ProductId != product.ProductId)
            throw new InvalidOperationException("Favorite was not displayed.");

        await main.OpenCartCommand.ExecuteAsync(null);
        var cart = Page<CartViewModel>(main);
        if (cart.Items.Single().Quantity != 1) throw new InvalidOperationException("Cart quantity");
        await cart.CheckoutCommand.ExecuteAsync(null);

        await main.OpenOrdersCommand.ExecuteAsync(null);
        if (Page<OrderViewModel>(main).Orders.Count != 1) throw new InvalidOperationException("Checkout");
        await main.OpenProfileCommand.ExecuteAsync(null);
        if (Page<ProfileViewModel>(main).Login != "admin") throw new InvalidOperationException("Profile");
        await main.OpenAdminCommand.ExecuteAsync(null);
        if (Page<AdminViewModel>(main).TabControl.Items.Count == 0) throw new InvalidOperationException("Admin tabs");

        await main.SignOutCommand.ExecuteAsync(null);
        if (!main.IsGuest || main.NavigationService.CanGoBack) throw new InvalidOperationException("Sign out");
        Page<CatalogViewModel>(main);
    }

    private static T Page<T>(MainViewModel main) where T : PageViewModel
    {
        if (main.NavigationService.CurrentPage is T { HasError: false } page) return page;
        throw new InvalidOperationException($"Expected {typeof(T).Name}. {main.NavigationService.CurrentPage?.ErrorMessage}");
    }
}
