using Xunit;

namespace BG.BegunOk.Customers.Dal.IntegrationTests;

public sealed class AddressRepositoryTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private readonly AddressRepository repository = database.Repository;

    [Fact]
    public async Task ListReturnsNoAddressesForNewAccountTest()
    {
        Assert.Empty(await repository.ListAddressesAsync(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task ListReturnsOnlyTheAccountsAddressesInOrderTest()
    {
        var account = Guid.NewGuid();
        await repository.AddAddressAsync(account, "ул. Береговая, 10", default);
        await repository.AddAddressAsync(account, "ул. Академическая, 1", default);
        await repository.AddAddressAsync(Guid.NewGuid(), "ул. Весенняя, 3", default);

        Assert.Equal(["ул. Академическая, 1", "ул. Береговая, 10"],
            await repository.ListAddressesAsync(account, default));
    }

    [Fact]
    public async Task AddingTheSameAddressTwiceKeepsOneRowTest()
    {
        var account = Guid.NewGuid();
        const string address = "ул. Академическая, 1";
        await repository.AddAddressAsync(account, address, default);
        await repository.AddAddressAsync(account, address, default);

        Assert.Equal(address, Assert.Single(await repository.ListAddressesAsync(account, default)));
    }

    [Fact]
    public async Task RemovingAnAddressKeepsOtherAccountsAndAddressesTest()
    {
        var account = Guid.NewGuid();
        var otherAccount = Guid.NewGuid();
        const string address = "ул. Академическая, 1";
        const string otherAddress = "ул. Береговая, 10";
        await repository.AddAddressAsync(account, address, default);
        await repository.AddAddressAsync(account, otherAddress, default);
        await repository.AddAddressAsync(otherAccount, address, default);

        await repository.RemoveAddressAsync(account, address, default);
        await repository.RemoveAddressAsync(account, address, default);

        Assert.Equal(otherAddress, Assert.Single(await repository.ListAddressesAsync(account, default)));
        Assert.Equal(address, Assert.Single(await repository.ListAddressesAsync(otherAccount, default)));
    }

    [Fact]
    public async Task SchemaCheckSucceedsAfterMigrationsTest()
    {
        await repository.CheckSchemaAsync(default);
    }
}
