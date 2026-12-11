namespace BG.BegunOk.Orders.Bll;

public interface IWarehouse
{
    Task<AllocationResult> AllocateAsync(Order order, bool checkout, CancellationToken cancellationToken);
}

public enum AllocationResult
{
    Allocated,
    Conflict,
    Unavailable
}
