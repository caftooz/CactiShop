using System.Windows;
using System.Windows.Controls;
using CactiShop.Desktop.ViewModels;

namespace CactiShop.Desktop.Views;

public partial class CatalogView : UserControl
{
    public CatalogView()
    {
        InitializeComponent();
    }

    private async void LoadProductImage(object sender, RoutedEventArgs args)
    {
        if (sender is Image { DataContext: ProductSummaryViewModel { Image: null } product })
            await product.LoadImageAsync();
    }
}
