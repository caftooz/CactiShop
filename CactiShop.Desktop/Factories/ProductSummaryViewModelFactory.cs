using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;
using CactiShop.Desktop.ViewModels;

namespace CactiShop.Desktop.Factories;

public class ProductSummaryViewModelFactory(INavigationService nav, IImageService img, ICartService cart, IFavoriteService favorites, ISessionService session, IDialogService dialogs)
{
    public ProductSummaryViewModel Create(ProductSummary model, int quantity = 0) => new(model, quantity, nav, img, cart, favorites, session, dialogs);
}
