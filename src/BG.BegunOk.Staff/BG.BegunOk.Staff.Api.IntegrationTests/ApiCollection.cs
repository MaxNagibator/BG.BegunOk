using Xunit;

namespace BG.BegunOk.Staff.Api.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Staff HTTP API";
}
