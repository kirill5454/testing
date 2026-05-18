namespace ToyStoreApp.Models;

/// <summary>
/// Роль учётной записи в базе данных (гость в БД не хранится).
/// </summary>
public enum UserRole
{
    Guest = 0,
    Client = 1,
    Manager = 2,
    Administrator = 3
}
