using CactiShop.Desktop;
using CactiShop.Desktop.Views;
using System.Windows.Controls;

namespace CactiShop.Smoke;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        System.Windows.Application.ResourceAssembly = typeof(App).Assembly;
        var app = new App();
        app.InitializeComponent();
        UserControl[] views = [new CartView(), new AdminView(), new FavoritesView(), new ProfileView(), new OrdersView()];
        if (views.Any(view => view.Content is null))
            throw new InvalidOperationException("A menu page did not initialize its XAML.");

        Task.Run(ServiceChecks.RunAsync).GetAwaiter().GetResult();
    }
}
