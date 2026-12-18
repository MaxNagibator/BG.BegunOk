using Xunit;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Orders HTTP API";
}
