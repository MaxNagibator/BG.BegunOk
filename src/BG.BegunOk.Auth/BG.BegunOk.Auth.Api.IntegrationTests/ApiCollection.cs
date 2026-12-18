using Xunit;

namespace BG.BegunOk.Auth.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Auth HTTP API";
}
