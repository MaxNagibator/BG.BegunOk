namespace BG.BegunOk.Orders.Bll;

public enum OrderOutcome
{
    Invalid,
    Conflict,
    WarehouseUnavailable,
    Reserved,
    Created,
    Found,
    NotFound,
    Updated
}
