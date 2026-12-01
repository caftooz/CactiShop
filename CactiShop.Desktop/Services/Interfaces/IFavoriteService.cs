namespace CactiShop.Desktop.Services.Interfaces;

public interface IFavoriteService
{
    IReadOnlyCollection<int> GetIds();
    bool Contains(int productId);
    void Toggle(int productId);
    void Remove(int productId);
}
