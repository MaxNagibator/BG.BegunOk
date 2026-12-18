using BG.BegunOk.Orders.Bll;

namespace BG.BegunOk.Orders.Api.IntegrationTests;

public sealed class TestWarehouse : IWarehouse
{
    public Task<AllocationResult> AllocateAsync(Order order, bool checkout, CancellationToken cancellationToken)
    {
        return Task.FromResult(AllocationResult.Allocated);
    }
}
