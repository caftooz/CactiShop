using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CactiShop.Desktop.ViewModels;

public partial class ProfileViewModel(ISessionService session) : PageViewModel
{
    public string Login => session.CurrentUser?.Login ?? "Гость";
    public string Role => session.CurrentUser?.Role.ToString() ?? "Не авторизован";
    public override Task OnNavigatedToAsync(object? parameter)
    { OnPropertyChanged(nameof(Login)); OnPropertyChanged(nameof(Role)); return Task.CompletedTask; }
}
