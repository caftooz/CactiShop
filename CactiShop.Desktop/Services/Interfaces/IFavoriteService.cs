namespace CactiShop.Desktop.Services.Interfaces;

public interface IFavoriteService
{
    IReadOnlyCollection<int> GetIds();
    bool Contains(int productId);
    Task RefreshAsync();
    Task ToggleAsync(int productId);
    Task RemoveAsync(int productId);
}
