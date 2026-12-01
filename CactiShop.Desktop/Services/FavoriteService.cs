using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services;

/// <summary>Local favorites for the current desktop app session.</summary>
public sealed class FavoriteService(ISessionService session) : IFavoriteService
{
    private readonly HashSet<(string Login, int Id)> _ids = [];
    private readonly object _sync = new();
    public IReadOnlyCollection<int> GetIds() { lock (_sync) return _ids.Where(x => x.Login == session.CurrentUser?.Login).Select(x => x.Id).ToArray(); }
    public bool Contains(int productId) { lock (_sync) return session.CurrentUser is { } user && _ids.Contains((user.Login, productId)); }
    public void Toggle(int productId)
    {
        if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
        var key = (session.CurrentUser?.Login ?? throw new InvalidOperationException("Войдите в аккаунт."), productId);
        lock (_sync) if (!_ids.Add(key)) _ids.Remove(key);
    }
    public void Remove(int productId) { lock (_sync) if (session.CurrentUser is { } user) _ids.Remove((user.Login, productId)); }
}
