using System.Windows;
using System.Windows.Threading;
using CactiShop.Desktop.Factories;
using CactiShop.Desktop.Services;
using CactiShop.Desktop.Services.Api;
using CactiShop.Desktop.Services.Fake;
using CactiShop.Desktop.Services.Interfaces;
using CactiShop.Desktop.ViewModels;
using CactiShop.Desktop.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CactiShop.Desktop;

public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureServices((context, services) => ConfigureServices(context.Configuration, services))
            .Build();

        DispatcherUnhandledException += OnUnhandledException;
    }

    private static void ConfigureServices(IConfiguration config, IServiceCollection services)
    {
        // Global services
        services.AddSingleton<ISessionService, SessionService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IFavoriteService, FavoriteService>();

        // Options
        var apiOptions = config.GetSection(ApiOptions.SectionName).Get<ApiOptions>()
                 ?? throw new InvalidOperationException("Нет секции Api в appsettings.json");

        services.AddOptions<ApiOptions>()
            .Bind(config.GetSection(ApiOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton(apiOptions);
        // API services
        if (apiOptions.UseFake)
        {
            services.AddSingleton<IImageService, FakeImageService>();
            services.AddSingleton<FakeCatalogService>();
            services.AddSingleton<ICatalogService>(sp => sp.GetRequiredService<FakeCatalogService>());
            services.AddSingleton<IAuthService, FakeAuthService>();
            services.AddSingleton<FakeCartService>();
            services.AddSingleton<ICartService>(sp => sp.GetRequiredService<FakeCartService>());
            services.AddSingleton<FakeOrderService>();
            services.AddSingleton<IOrderService>(sp => sp.GetRequiredService<FakeOrderService>());
            services.AddSingleton<IAdminService, FakeAdminService>();
        }
        else
        {
            services.AddHttpClient<ApiClient>(http =>
            {
                http.BaseAddress = new Uri(apiOptions.BaseUrl);
                http.Timeout = TimeSpan.FromSeconds(15);
            }).ConfigurePrimaryHttpMessageHandler(() => new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false });
            services.AddHttpClient(ImageService.HttpClientName, http =>
            {
                http.BaseAddress = new Uri(new Uri(apiOptions.BaseUrl), "image/");
                http.Timeout = TimeSpan.FromSeconds(15);
            });
            services.AddSingleton<IImageService, ImageService>();
            services.AddTransient<ICatalogService, CatalogService>();
            services.AddTransient<IAuthService, AuthService>();
            services.AddTransient<ICartService, CartService>();
            services.AddTransient<IOrderService, OrderService>();
            services.AddTransient<IAdminService, AdminService>();
        }

        // ViewModels
        services.AddSingleton<MainViewModel>();

        services.AddTransient<CatalogViewModel>();
        services.AddTransient<ProductDetailsViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<CartViewModel>();
        services.AddTransient<FavoritesViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<OrderViewModel>();
        services.AddTransient<AdminViewModel>();

        // Factories
        services.AddSingleton<ProductSummaryViewModelFactory>();

        // Windows
        services.AddSingleton<MainWindow>();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            await _host.StartAsync();
            _host.Services.GetRequiredService<MainWindow>().Show();
            await _host.Services.GetRequiredService<INavigationService>().NavigateToAsync<CatalogViewModel>();
        }
        catch (Exception ex)
        {
            _host.Services.GetRequiredService<IDialogService>().ShowError($"Не удалось запустить приложение: {ex.Message}");
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        _host.Dispose();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _host.Services.GetRequiredService<IDialogService>().ShowError("Что-то пошло не так: " + e.Exception.Message);
        e.Handled = true;
    }
}
