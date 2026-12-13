using System.Windows.Media;
using CactiShop.Desktop.Models;
using CactiShop.Desktop.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CactiShop.Desktop.ViewModels;

public partial class ProductSummaryViewModel : ProductActionsViewModel
{
    private readonly INavigationService _navigation;
    private readonly IImageService _images;
    private readonly ProductSummary _model;

    public ProductSummaryViewModel(ProductSummary model, int quantity, INavigationService navigation,
        IImageService images, ICartService cart, IFavoriteService favorites, ISessionService session,
        IDialogService dialogs) : base(cart, favorites, session, dialogs)
    {
        _navigation = navigation;
        _images = images;
        _model = model;
        ProductId = model.Id;
        Stock = model.StockQuantity;
        Quantity = quantity;
    }

    public string Name => _model.Name;
    public string CategoryName => _model.CategoryName;
    public string StockText => Stock == 0 ? "Нет в наличии" : $"Остаток: {Stock}";
    public string PriceText => $"{_model.Price:0.00} ₽";
    public string AvgRatingText => _model.AvgRating == null ? "Нет оценок" : $"★ {_model.AvgRating:0.0}";

    [ObservableProperty]
    private ImageSource? _image;

    public async Task LoadImageAsync() => Image = await _images.GetImageAsync(_model.ImageUrl);

    [RelayCommand]
    private Task OpenProductAsync() => _navigation.NavigateToAsync<ProductDetailsViewModel>(ProductId);
}
