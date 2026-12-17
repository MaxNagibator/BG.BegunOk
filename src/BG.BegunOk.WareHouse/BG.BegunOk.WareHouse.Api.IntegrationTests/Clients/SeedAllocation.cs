namespace BG.BegunOk.WareHouse.Api.IntegrationTests.Clients;

/// <summary>Заголовок тестового резерва.</summary>
/// <param name="CustomerId">Идентификатор покупателя.</param>
/// <param name="RequestId">Идентификатор складского запроса.</param>
/// <param name="ExpiresAt">Срок действия резерва в UTC.</param>
public sealed record SeedAllocation(Guid CustomerId, Guid RequestId, DateTime ExpiresAt);
