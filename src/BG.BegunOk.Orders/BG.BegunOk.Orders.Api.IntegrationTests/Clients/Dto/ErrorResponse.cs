using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Ошибка запроса.
/// </summary>
/// <param name="Message">Сообщение об ошибке.</param>
public sealed record ErrorResponse(
    [property: JsonPropertyName("message"), JsonRequired] string Message);
