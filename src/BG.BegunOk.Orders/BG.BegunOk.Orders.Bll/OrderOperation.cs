namespace BG.BegunOk.Orders.Bll;

public sealed record OrderOperation(OrderOutcome Outcome, Order? Order = null, string? Message = null);
