namespace ToyStoreApp.Models;

public sealed class UserAccount
{
    public int UserId { get; init; }
    public string Login { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleName { get; init; }
    public UserRole Role { get; init; }

    public string FullName
    {
        get
        {
            var middle = string.IsNullOrWhiteSpace(MiddleName) ? string.Empty : $" {MiddleName}";
            return $"{LastName} {FirstName}{middle}".Trim();
        }
    }
}
