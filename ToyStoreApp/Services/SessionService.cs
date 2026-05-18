using ToyStoreApp.Models;

namespace ToyStoreApp.Services;

/// <summary>
/// Текущая сессия: гость или авторизованный пользователь.
/// </summary>
public static class SessionService
{
    public static UserAccount? CurrentUser { get; set; }

    public static bool IsGuest => CurrentUser is null;

    public static UserRole Role => CurrentUser?.Role ?? UserRole.Guest;

    public static string DisplayName => IsGuest ? "Гость" : CurrentUser!.FullName;

    public static void Logout() => CurrentUser = null;
}
