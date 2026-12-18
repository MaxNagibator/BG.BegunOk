namespace BG.BegunOk.Orders.Bll;

public sealed class BusinessConflictException(string message) : BusinessException(message)
{
}
