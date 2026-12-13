using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        if (Environment.GetEnvironmentVariable("Api__UseFake") is null)
            Environment.SetEnvironmentVariable("Api__UseFake", "true");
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
                await CheckCatalogAsync(app.MainWindow, Page<CatalogViewModel>(mainViewModel));
                await CheckMenuAsync(app.MainWindow, mainViewModel);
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

    private static async Task CaptureAsync(Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("SHOP_SCREENSHOTS") is not { } directory) return;
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        var root = (FrameworkElement)window.Content;
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
            (int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        System.IO.Directory.CreateDirectory(directory);
        using var output = System.IO.File.Create(System.IO.Path.Combine(directory, name + ".png"));
        encoder.Save(output);
    }

    private static async Task CheckCatalogAsync(Window window, CatalogViewModel catalog)
    {
        var products = catalog.Products;
        catalog.Products = Enumerable.Repeat(products[0], 500).ToArray();
        window.UpdateLayout();

        var view = Descendants(window).OfType<CatalogView>().Single();
        var rows = (ItemsControl)view.FindName("CatalogRows");
        if (rows.Items.Count < 20 || rows.ItemContainerGenerator.ContainerFromIndex(0) is null ||
            rows.ItemContainerGenerator.ContainerFromIndex(rows.Items.Count - 1) is not null)
            throw new InvalidOperationException("The catalog must only render rows near the viewport.");

        var scroll = Descendants(rows).OfType<SmoothScrollViewer>().Single();
        if (VirtualizingPanel.GetScrollUnit(rows) != ScrollUnit.Pixel || scroll.ScrollableHeight <= 0)
            throw new InvalidOperationException("The catalog must allow pixel scrolling.");

        var lines = SystemParameters.WheelScrollLines;
        if (lines != 0)
        {
            var distance = lines < 0 ? scroll.ViewportHeight : 24d * lines;
            var expected = Math.Min(distance, scroll.ScrollableHeight);
            scroll.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
            {
                RoutedEvent = UIElement.PreviewMouseWheelEvent
            });
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            while (Math.Abs(scroll.VerticalOffset - expected) > 1)
                await Task.Delay(20, timeout.Token);
        }

        scroll.ScrollToTop();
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

    private static void CheckProductHitAreas<TView>(Window window, bool catalog = false) where TView : UserControl
    {
        window.UpdateLayout();
        var view = Descendants(window).OfType<TView>().Single();
        var card = Descendants(view).OfType<Button>().First(button => button.Name == "OpenProductCard");
        var surface = (Grid)card.Parent;
        var bodyPoint = catalog ? new Point(surface.ActualWidth / 2, 60) : new Point(12, surface.ActualHeight / 2);
        if (!ReferenceEquals(HitButton(surface, bodyPoint), card))
            throw new InvalidOperationException($"{typeof(TView).Name}: the card body must open the product.");

        foreach (var action in Descendants(surface).OfType<Button>().Where(button => button != card && button.IsVisible && button.IsEnabled))
        {
            var center = action.TranslatePoint(new Point(action.ActualWidth / 2, action.ActualHeight / 2), surface);
            if (!ReferenceEquals(HitButton(surface, center), action))
                throw new InvalidOperationException($"{typeof(TView).Name}: a product action was covered by the card.");
        }
    }

    private static Button? HitButton(UIElement surface, Point point)
    {
        var hit = surface.InputHitTest(point) as DependencyObject;
        while (hit is not null && hit != surface)
        {
            if (hit is Button button) return button;
            hit = VisualTreeHelper.GetParent(hit);
        }

        return null;
    }

    private static async Task CheckMenuAsync(Window window, MainViewModel main)
    {
        UserControl[] views = [new CartView(), new AdminView(), new FavoritesView(), new ProfileView(), new OrdersView()];
        if (views.Any(view => view.Content is null))
            throw new InvalidOperationException("A menu page did not initialize its XAML.");

        await main.SignInCommand.ExecuteAsync(null);
        var login = Page<LoginViewModel>(main);
        login.Login = login.Password = "admin";
        await login.SignInCommand.ExecuteAsync(null);

        CheckProductHitAreas<CatalogView>(window, catalog: true);
        var product = Page<CatalogViewModel>(main).Products.First();
        await product.IncreaseQuantityCommand.ExecuteAsync(null);
        await product.ToggleFavoriteCommand.ExecuteAsync(null);

        await CaptureAsync(window, "catalog");
        await main.OpenFavoritesCommand.ExecuteAsync(null);
        CheckProductHitAreas<FavoritesView>(window);
        var favorite = Page<FavoritesViewModel>(main).Products.Single();
        await favorite.OpenProductCommand.ExecuteAsync(null);
        if (Page<ProductDetailsViewModel>(main).ProductId != product.ProductId)
            throw new InvalidOperationException("Favorite product link");
        await Page<ProductDetailsViewModel>(main).GoBackCommand.ExecuteAsync(null);
        Page<FavoritesViewModel>(main);

        await main.OpenCartCommand.ExecuteAsync(null);
        CheckProductHitAreas<CartView>(window);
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
        await main.OpenCatalogCommand.ExecuteAsync(null);
        product = Page<CatalogViewModel>(main).Products.First();
        await product.IncreaseQuantityCommand.ExecuteAsync(null);
        await product.OpenProductCommand.ExecuteAsync(null);
        var details = Page<ProductDetailsViewModel>(main);
        details.Draft = "Понравилось";
        details.Rating = 4;
        await details.SaveReviewCommand.ExecuteAsync(null);
        if (details.Reviews.Single().Rate != 4) throw new InvalidOperationException("Review");
        await CaptureAsync(window, "details");
        await details.BuyNowCommand.ExecuteAsync(null);
        var direct = Page<CartViewModel>(main);
        if (!direct.IsDirect || direct.CanDeliver) throw new InvalidOperationException("Direct order");
        await CaptureAsync(window, "checkout");
        await direct.CheckoutCommand.ExecuteAsync(null);
        await main.OpenCartCommand.ExecuteAsync(null);
        if (Page<CartViewModel>(main).Items.Single().Quantity != 1) throw new InvalidOperationException("Cart preservation");
        await main.OpenOrdersCommand.ExecuteAsync(null);
        var history = Page<OrderViewModel>(main);
        var newest = history.Orders.First().Id;
        history.SortIndex = 1;
        if (history.Orders.Count != 2 || history.Orders.Last().Id != newest) throw new InvalidOperationException("Sort");
        await main.OpenProfileCommand.ExecuteAsync(null);
        if (Page<ProfileViewModel>(main).Login != "admin") throw new InvalidOperationException("Profile");
        await main.OpenAdminCommand.ExecuteAsync(null);
        if (Page<AdminViewModel>(main).TabControl.Items.Count == 0) throw new InvalidOperationException("Admin tabs");
        window.UpdateLayout();
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        window.UpdateLayout();
        await CaptureAsync(window, "admin");
        var admin = Descendants(window).OfType<AdminView>().Single();
        var productGrid = Descendants(admin).OfType<DataGrid>().Single();
        var productRow = Descendants(productGrid).OfType<DataGridRow>().First();
        var thumbnail = Descendants(productRow).OfType<Image>().First();
        if (productRow.ActualHeight < 104 || thumbnail.ActualHeight < 88 || thumbnail.Stretch != Stretch.Uniform)
            throw new InvalidOperationException($"The product row must fit the whole thumbnail. Row {productRow.ActualHeight}, image {thumbnail.ActualHeight}, stretch {thumbnail.Stretch}");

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
