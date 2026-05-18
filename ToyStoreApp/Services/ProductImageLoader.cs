using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ToyStoreApp.Services;

/// <summary>
/// Загрузка изображения товара или заглушки picture.png из ресурсов.
/// </summary>
public static class ProductImageLoader
{
    private static readonly Uri PlaceholderUri = new("avares://ToyStoreApp/Assets/picture.png");

    public static Bitmap LoadPlaceholder()
    {
        using var stream = AssetLoader.Open(PlaceholderUri);
        return new Bitmap(stream);
    }

    public static Bitmap LoadForProduct(string? photoPathFromDb)
    {
        var full = ImageStorageService.ResolveToFullPath(photoPathFromDb);
        if (!string.IsNullOrWhiteSpace(full) && File.Exists(full))
        {
            try
            {
                return new Bitmap(full);
            }
            catch
            {
                return LoadPlaceholder();
            }
        }

        return LoadPlaceholder();
    }
}
