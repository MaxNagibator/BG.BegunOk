namespace BG.BegunOk.Orders.Bll.Models;

public sealed record OrderOperation(OrderOutcome Outcome, Order? Order = null);
