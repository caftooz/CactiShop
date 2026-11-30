using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services;

/// <summary>Local favorites for the current desktop app session.</summary>
public sealed class FavoriteService : IFavoriteService
{
    private readonly HashSet<int> _ids = [];
    private readonly object _sync = new();
    public IReadOnlyCollection<int> GetIds() { lock (_sync) return _ids.ToArray(); }
    public bool Contains(int productId) { lock (_sync) return _ids.Contains(productId); }
    public void Toggle(int productId)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
        lock (_sync) if (!_ids.Add(productId)) _ids.Remove(productId);
    }
    public void Remove(int productId) { lock (_sync) _ids.Remove(productId); }
}
