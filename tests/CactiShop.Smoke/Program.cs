using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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

                var mainViewModel = (MainViewModel)app.MainWindow.DataContext;
                CheckCatalogVirtualization(app.MainWindow, Page<CatalogViewModel>(mainViewModel));
                await CheckMenuAsync(mainViewModel);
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

    private static void CheckCatalogVirtualization(Window window, CatalogViewModel catalog)
    {
        var products = catalog.Products;
        catalog.Products = Enumerable.Repeat(products[0], 500).ToArray();
        window.UpdateLayout();

        var view = Descendants(window).OfType<CatalogView>().Single();
        var rows = (ItemsControl)view.FindName("CatalogRows");
        if (rows.Items.Count < 20 || rows.ItemContainerGenerator.ContainerFromIndex(0) is null ||
            rows.ItemContainerGenerator.ContainerFromIndex(rows.Items.Count - 1) is not null)
            throw new InvalidOperationException("The catalog must only render rows near the viewport.");

        catalog.Products = products;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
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
        var favorite = Page<FavoritesViewModel>(main).Products.Single();
        await favorite.OpenProductCommand.ExecuteAsync(null);
        if (Page<ProductDetailsViewModel>(main).ProductId != product.ProductId)
            throw new InvalidOperationException("Favorite product link");
        await Page<ProductDetailsViewModel>(main).GoBackCommand.ExecuteAsync(null);
        Page<FavoritesViewModel>(main);

        await main.OpenCartCommand.ExecuteAsync(null);
        var cart = Page<CartViewModel>(main);
        var line = cart.Items.Single();
        await cart.OpenProductCommand.ExecuteAsync(line);
        if (Page<ProductDetailsViewModel>(main).ProductId != product.ProductId)
            throw new InvalidOperationException("Cart product link");
        await Page<ProductDetailsViewModel>(main).GoBackCommand.ExecuteAsync(null);
        cart = Page<CartViewModel>(main);
        await cart.DecreaseCommand.ExecuteAsync(cart.Items.Single());
        if (!cart.IsEmpty || cart.CheckoutCommand.CanExecute(null) || cart.ClearCommand.CanExecute(null))
            throw new InvalidOperationException("Empty cart state");

        await main.OpenCatalogCommand.ExecuteAsync(null);
        product = Page<CatalogViewModel>(main).Products.First();
        await product.IncreaseQuantityCommand.ExecuteAsync(null);
        await main.OpenCartCommand.ExecuteAsync(null);
        cart = Page<CartViewModel>(main);
        await cart.IncreaseCommand.ExecuteAsync(cart.Items.Single());
        line = cart.Items.Single();
        if (line.Quantity != 2 || cart.Total != 2 * line.Price)
            throw new InvalidOperationException("Cart quantity and total");
        cart.UseDelivery = true;
        if (cart.CheckoutCommand.CanExecute(null))
            throw new InvalidOperationException("Delivery without an address");
        cart.UseDelivery = false;
        await cart.CheckoutCommand.ExecuteAsync(null);

        await main.OpenOrdersCommand.ExecuteAsync(null);
        var ordered = Page<OrderViewModel>(main).Orders.Single().OrderProducts.Single();
        if (ordered.ProductName != line.Name || ordered.ProductQuantity != 2 || ordered.ProductPrice != line.Price)
            throw new InvalidOperationException("Order products");
        await main.OpenProfileCommand.ExecuteAsync(null);
        if (Page<ProfileViewModel>(main).Login != "admin") throw new InvalidOperationException("Profile");
        await main.OpenAdminCommand.ExecuteAsync(null);
        if (Page<AdminViewModel>(main).TabControl.Items.Count == 0) throw new InvalidOperationException("Admin tabs");

        await main.SignOutCommand.ExecuteAsync(null);
        if (!main.IsGuest || main.NavigationService.CanGoBack) throw new InvalidOperationException("Sign out");
        if (main.OpenCartCommand.CanExecute(null) || main.OpenFavoritesCommand.CanExecute(null)
            || main.OpenOrdersCommand.CanExecute(null) || main.OpenAdminCommand.CanExecute(null))
            throw new InvalidOperationException("Guest navigation");
        Page<CatalogViewModel>(main);
    }

    private static T Page<T>(MainViewModel main) where T : PageViewModel
    {
        if (main.NavigationService.CurrentPage is T { HasError: false } page) return page;
        throw new InvalidOperationException($"Expected {typeof(T).Name}. {main.NavigationService.CurrentPage?.ErrorMessage}");
    }
}
