using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using System.Globalization;
using ToyStoreApp.Services;

namespace ToyStoreApp.Converters;

public sealed class ProductPhotoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value as string;
        return ProductImageLoader.LoadForProduct(path);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
