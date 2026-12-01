using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public abstract partial class ProductActionsViewModel(
    ICartService cart, IFavoriteService favorites, ISessionService session, IDialogService dialogs) : PageViewModel
{
    public int ProductId { get; protected set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInCart))]
    private int _quantity;

    public bool HasInCart => Quantity > 0;
    public string FavoriteIcon => favorites.Contains(ProductId) ? "♥" : "♡";

    protected async Task LoadQuantityAsync()
    {
        Quantity = session.IsLoggedIn ? await cart.GetProductQuantity(ProductId) : 0;
    }

    public override async Task<bool> OnNavigatingFromAsync()
    {
        if (IncreaseQuantityCommand.ExecutionTask is { } increase) await increase;
        if (DecreaseQuantityCommand.ExecutionTask is { } decrease) await decrease;
        return true;
    }

    private bool RequireLogin()
    {
        if (session.IsLoggedIn) return true;
        dialogs.ShowInfo("Чтобы изменить корзину или избранное, войдите в аккаунт.");
        return false;
    }

    [RelayCommand]
    private void ToggleFavorite()
    {
        if (!RequireLogin()) return;
        favorites.Toggle(ProductId);
        OnPropertyChanged(nameof(FavoriteIcon));
    }

    [RelayCommand]
    private Task IncreaseQuantityAsync() => ChangeQuantityAsync(1);

    [RelayCommand]
    private Task DecreaseQuantityAsync() => ChangeQuantityAsync(-1);

    private async Task ChangeQuantityAsync(int delta)
    {
        if (!RequireLogin() || IsBusy) return;
        var quantity = Quantity + delta;
        if (quantity is < 0 or > 99) return;
        await RunAsync(async () =>
        {
            await cart.SetProductQuantity(ProductId, quantity);
            Quantity = quantity;
        });
        if (ErrorMessage is { } message) dialogs.ShowError(message);
    }
}
