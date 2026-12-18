using System.Text.Json.Serialization;

namespace BG.BegunOk.Orders.ApiClient.Dto;

/// <summary>
/// Карточка каталога со статусом синхронизации со складом.
/// </summary>
public sealed record StaffProductResponse(
    [property: JsonPropertyName("id"), JsonRequired] string Id,
    [property: JsonPropertyName("article"), JsonRequired] string Article,
    [property: JsonPropertyName("name"), JsonRequired] string Name,
    [property: JsonPropertyName("category"), JsonRequired] string Category,
    [property: JsonPropertyName("size"), JsonRequired] string Size,
    [property: JsonPropertyName("price"), JsonRequired] int Price,
    [property: JsonPropertyName("revision"), JsonRequired] long Revision,
    [property: JsonPropertyName("warehouseSyncPending"), JsonRequired] bool WarehouseSyncPending);
