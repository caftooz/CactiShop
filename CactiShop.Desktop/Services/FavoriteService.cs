using System.Net.Http;
using CactiShop.Contracts;
using CactiShop.Desktop.Services.Api;
using CactiShop.Desktop.Services.Interfaces;

namespace CactiShop.Desktop.Services;

public sealed class FavoriteService(ISessionService session, ApiClient? api = null) : IFavoriteService
{
    private readonly Dictionary<string, HashSet<int>> _byLogin = [];
    private HashSet<int> Items(string login)
    {
        if (!_byLogin.TryGetValue(login, out var ids)) _byLogin[login] = ids = [];
        return ids;
    }

    public async Task RefreshAsync()
    {
        if (api is null || session.CurrentUser is not { } user) return;
        var ids = await api.GetAsync<int[]>(ApiRoutes.Favorites);
        _byLogin[user.Login] = ids.ToHashSet();
    }

    public IReadOnlyCollection<int> GetIds() => session.CurrentUser is { } user ? Items(user.Login).ToArray() : [];
    public bool Contains(int id) => session.CurrentUser is { } user && Items(user.Login).Contains(id);
    public Task ToggleAsync(int id) => SetAsync(id, !Contains(id));
    public Task RemoveAsync(int id) => SetAsync(id, false);

    private async Task SetAsync(int id, bool add)
    {
        var user = session.CurrentUser ?? throw new InvalidOperationException("Войдите в аккаунт.");
        if (api is not null)
            await api.SendAsync(add ? HttpMethod.Put : HttpMethod.Delete, $"{ApiRoutes.Favorites}/{id}");
        if (add) Items(user.Login).Add(id);
        else Items(user.Login).Remove(id);
    }
}
