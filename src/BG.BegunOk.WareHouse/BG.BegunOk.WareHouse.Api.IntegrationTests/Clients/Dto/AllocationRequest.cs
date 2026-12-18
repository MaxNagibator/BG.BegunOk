using System.Text.Json.Serialization;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients.Dto;

/// <summary>
/// Резервирование или списание товара.
/// </summary>
public sealed record AllocationRequest(
    [property: JsonPropertyName("items")] Dictionary<string, int>? Items,
    [property: JsonPropertyName("checkout")] bool Checkout);
