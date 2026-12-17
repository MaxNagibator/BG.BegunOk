using Xunit;

namespace BG.BegunOk.WareHouse.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class WarehouseApiCollection : ICollectionFixture<WarehouseApiFixture>
{
    public const string Name = "Warehouse API";
}
