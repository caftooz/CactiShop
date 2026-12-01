using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;
    private readonly IAuthService _authService;

    public MainViewModel(INavigationService navigationService, ISessionService sessionService, IAuthService authService)
    {
        NavigationService = navigationService;
        _sessionService = sessionService;
        _authService = authService;

        _sessionService.CurrentUserChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsLoggedIn));
            OnPropertyChanged(nameof(IsGuest));
            OnPropertyChanged(nameof(IsAdmin));
            OnPropertyChanged(nameof(UserTitle));
            OpenCartCommand.NotifyCanExecuteChanged();
            OpenFavoritesCommand.NotifyCanExecuteChanged();
            OpenProfileCommand.NotifyCanExecuteChanged();
            OpenOrdersCommand.NotifyCanExecuteChanged();
            OpenAdminCommand.NotifyCanExecuteChanged();
            SignInCommand.NotifyCanExecuteChanged();
            SignOutCommand.NotifyCanExecuteChanged();
        };
    }

    public INavigationService NavigationService { get; }

    public bool IsLoggedIn => _sessionService.IsLoggedIn;
    public bool IsGuest => !_sessionService.IsLoggedIn;
    public bool IsAdmin => _sessionService.IsAdmin;
    public string UserTitle => _sessionService.CurrentUser?.Login ?? "Гость";


    [RelayCommand]
    private Task OpenCatalogAsync() => NavigationService.NavigateToAsync<CatalogViewModel>(clearHistory: true);

    [RelayCommand(CanExecute = nameof(IsLoggedIn))]
    private Task OpenCartAsync() => IsLoggedIn
        ? NavigationService.NavigateToAsync<CartViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsLoggedIn))]
    private Task OpenFavoritesAsync() => IsLoggedIn
        ? NavigationService.NavigateToAsync<FavoritesViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsLoggedIn))]
    private Task OpenProfileAsync() => IsLoggedIn
        ? NavigationService.NavigateToAsync<ProfileViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsLoggedIn))]
    private Task OpenOrdersAsync() => IsLoggedIn
        ? NavigationService.NavigateToAsync<OrderViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsAdmin))]
    private Task OpenAdminAsync() => IsAdmin
        ? NavigationService.NavigateToAsync<AdminViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsGuest))]
    private Task SignInAsync() => IsGuest
        ? NavigationService.NavigateToAsync<LoginViewModel>()
        : Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(IsLoggedIn))]
    private async Task SignOutAsync()
    {
        if (!IsLoggedIn) return;
        _authService.Logout();
        await NavigationService.NavigateToAsync<CatalogViewModel>(clearHistory: true);
    }
}
