using Xunit;

namespace BG.BegunOk.Customers.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Customers HTTP API";
}
