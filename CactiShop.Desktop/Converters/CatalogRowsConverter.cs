using System.Globalization;
using System.Windows.Data;
using CactiShop.Desktop.ViewModels;

namespace CactiShop.Desktop.Converters;

public sealed class CatalogRowsConverter : IMultiValueConverter
{
    // A card takes 220 px plus its 12 px right margin.
    private const double CardWidth = 232;

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not IReadOnlyList<ProductSummaryViewModel> products)
            return Array.Empty<ProductSummaryViewModel[]>();

        var width = values[1] is double actualWidth ? actualWidth : 0;
        var columns = Math.Max(1, (int)((width - System.Windows.SystemParameters.VerticalScrollBarWidth) / CardWidth));
        return products.Chunk(columns).ToArray();
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        targetTypes.Select(_ => Binding.DoNothing).ToArray();
}
