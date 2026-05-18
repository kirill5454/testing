using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace ToyStoreApp.Services;

/// <summary>
/// Сохранение изображений товара в папку приложения с ограничением 300×200.
/// </summary>
public static class ImageStorageService
{
    private const int TargetWidth = 300;
    private const int TargetHeight = 200;

    public static string ImagesDirectory =>
        Path.Combine(AppContext.BaseDirectory, "Images");

    public static void EnsureImagesDirectoryExists()
    {
        Directory.CreateDirectory(ImagesDirectory);
    }

    /// <summary>
    /// Сохраняет файл, возвращает относительный путь для записи в БД (Images/...).
    /// </summary>
    public static string SaveProductImage(string sourceFilePath, int productId)
    {
        EnsureImagesDirectoryExists();
        var extension = ".jpg";
        var fileName = $"product_{productId}{extension}";
        var fullPath = Path.Combine(ImagesDirectory, fileName);

        using (var image = Image.Load(sourceFilePath))
        {
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(TargetWidth, TargetHeight),
                Mode = ResizeMode.Max
            }));
            image.Save(fullPath);
        }

        return Path.Combine("Images", fileName);
    }

    public static void TryDeletePhysicalFile(string? relativeOrAbsolutePath)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolutePath))
        {
            return;
        }

        var full = Path.IsPathRooted(relativeOrAbsolutePath)
            ? relativeOrAbsolutePath
            : Path.Combine(AppContext.BaseDirectory, relativeOrAbsolutePath);

        try
        {
            if (File.Exists(full))
            {
                File.Delete(full);
            }
        }
        catch
        {
            // Удаление старого файла — вспомогательная операция; ошибку покажем только при сохранении нового.
        }
    }

    public static string? ResolveToFullPath(string? dbPath)
    {
        if (string.IsNullOrWhiteSpace(dbPath))
        {
            return null;
        }

        return Path.IsPathRooted(dbPath)
            ? dbPath
            : Path.Combine(AppContext.BaseDirectory, dbPath);
    }
}
