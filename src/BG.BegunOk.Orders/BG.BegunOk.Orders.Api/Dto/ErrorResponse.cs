namespace BG.BegunOk.Orders.Api.Dto;

/// <summary>
/// Ошибка запроса.
/// </summary>
/// <param name="Message">Сообщение об ошибке.</param>
public sealed record ErrorResponse(string Message);
