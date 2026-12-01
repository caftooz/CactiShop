using System.Windows.Media;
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

    [RelayCommand]
    private Task GoBackAsync() => _navigationService.GoBackAsync();
}
