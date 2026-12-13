using System.Windows.Media;
using CactiShop.Contracts.Catalog;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class ProductDetailsViewModel(
    ICatalogService _catalogService,
    INavigationService _navigationService,
    IImageService _imageService,
    ICartService _cartService,
    IFavoriteService favorites, ISessionService session, IDialogService dialogs
    ) : ProductActionsViewModel(_cartService, favorites, session, dialogs)
{

    [ObservableProperty]
    private bool _hasModel;
    public override Task OnNavigatedToAsync(object? parameter) => RunAsync(async () =>
    {
        if (parameter is not int id)
            throw new ArgumentException("Карточке товара нужен id товара.");

        var model = await _catalogService.GetProductAsync(id);
        HasModel = model != null;

        if (model is not null)
        {
            ProductId = model.Id;
            Stock = model.StockQuantity;
            Available = Stock > 0 && model.IsActive;
            Reviews = model.Reviews ?? [];
            var mine = Reviews.FirstOrDefault(r => r.Username == Session.CurrentUser?.Login);
            Draft = mine?.Body ?? "";
            Rating = mine?.Rate ?? 5;
            Availability = $"{(Stock > 0 ? $"В наличии: {Stock}" : "Нет в наличии")}  ·  В упаковке: {model.UnitsPerPack} шт.";
            Name = model.Name;
            CategoryName = model.CategoryName;
            PriceText = $"{model.Price:0.00} ₽";
            AvgRatingText = model.AvgRating == null ? "Нет оценок" : $"★ {model.AvgRating:0.0}";
            Description = model.Description;
        }


        Image = await _imageService.GetImageAsync(model?.ImageUrl);
        if (HasModel) await LoadQuantityAsync();
        OnPropertyChanged(nameof(FavoriteIcon));
    });

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _categoryName = string.Empty;

    [ObservableProperty]
    private string _priceText = string.Empty;

    [ObservableProperty]
    private string _avgRatingText = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private ImageSource? _image;

    [ObservableProperty] private bool _available;
    public bool SignedIn => Session.IsLoggedIn;
    public int[] Ratings { get; } = [5, 4, 3, 2, 1];
    [ObservableProperty] private int _rating = 5;
    [ObservableProperty] private string _draft = "";
    [ObservableProperty] private string _availability = "";
    [ObservableProperty] private IReadOnlyList<ProductReviewListDto> _reviews = [];

    [RelayCommand]
    private Task BuyNowAsync() => RequireLogin() && Stock > 0
        ? _navigationService.NavigateToAsync<CartViewModel>(ProductId)
        : Task.CompletedTask;

    [RelayCommand]
    private async Task SaveReviewAsync()
    {
        await RunAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(Draft)) throw new ArgumentException("Введите текст отзыва.");
            await _catalogService.SaveReviewAsync(ProductId, new ReviewRequest(Rating, Draft.Trim()));
        });
        if (!HasError) await OnNavigatedToAsync(ProductId);
    }

    [RelayCommand]
    private Task GoBackAsync() => _navigationService.GoBackAsync();
}
