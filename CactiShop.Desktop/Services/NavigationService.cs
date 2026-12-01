using CactiShop.Desktop.Services.Interfaces;
using CactiShop.Desktop.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace CactiShop.Desktop.Services;

public partial class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _services;
    private readonly Stack<(PageViewModel Page, object? Parameter)> _history = new();
    private object? _parameter;
    public bool CanGoBack => _history.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoBack))]
    private PageViewModel? _currentPage;

    public NavigationService(IServiceProvider services)
    {
        _services = services;
    }

    public async Task NavigateToAsync<TViewModel>(object? parameter = null, bool clearHistory = false) where TViewModel : PageViewModel
    {
        var page = _services.GetRequiredService<TViewModel>();

        if (CurrentPage is not null)
        {
            if (!await CurrentPage.OnNavigatingFromAsync())
                return;

            _history.Push((CurrentPage, _parameter));
        }

        if (clearHistory)
            _history.Clear();

        _parameter = parameter;
        CurrentPage = page;

        await page.OnNavigatedToAsync(parameter);
    }

    public async Task GoBackAsync()
    {
        if (!CanGoBack) return;
        if (CurrentPage is not null && !await CurrentPage.OnNavigatingFromAsync()) return;
        (CurrentPage, _parameter) = _history.Pop();
        if (CurrentPage is not null) await CurrentPage.OnNavigatedToAsync(_parameter);
    }

}
