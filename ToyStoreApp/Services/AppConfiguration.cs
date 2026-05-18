using Microsoft.Extensions.Configuration;

namespace ToyStoreApp.Services;

public static class AppConfiguration
{
    public static string LoadConnectionString()
    {
        var basePath = AppContext.BaseDirectory;
        var builder = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        var configuration = builder.Build();
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "В файле appsettings.json не задана строка подключения ConnectionStrings:Default.");
        }

        if (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            var relative = connectionString["Data Source=".Length..].Trim();
            if (!Path.IsPathRooted(relative))
            {
                var absolute = Path.Combine(basePath, relative);
                connectionString = $"Data Source={absolute}";
            }
        }

        return connectionString;
    }
}
