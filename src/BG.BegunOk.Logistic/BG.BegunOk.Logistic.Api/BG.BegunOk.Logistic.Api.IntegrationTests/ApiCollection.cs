using Xunit;

namespace BG.BegunOk.Logistic.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Logistic HTTP API";
}
