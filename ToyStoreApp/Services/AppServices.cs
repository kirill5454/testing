namespace ToyStoreApp.Services;

public static class AppServices
{
    public static DatabaseService Database { get; private set; } = null!;

    public static void Initialize()
    {
        ImageStorageService.EnsureImagesDirectoryExists();
        var connectionString = AppConfiguration.LoadConnectionString();
        Database = new DatabaseService(connectionString);
        Database.VerifyConnectionOrThrow();
    }
}
