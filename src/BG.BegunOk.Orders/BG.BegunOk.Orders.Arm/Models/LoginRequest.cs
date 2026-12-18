namespace BG.BegunOk.Orders.Arm.Models;

/// <summary>
/// Учётные данные сотрудника для сервиса авторизации.
/// </summary>
public sealed record LoginRequest(string Login, string Password);
