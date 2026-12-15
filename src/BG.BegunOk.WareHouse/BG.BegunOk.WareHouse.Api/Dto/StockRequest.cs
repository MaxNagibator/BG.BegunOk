namespace BG.BegunOk.WareHouse.Api.Dto;

public sealed record StockRequest(Dictionary<string, int>? Items, bool Checkout);
