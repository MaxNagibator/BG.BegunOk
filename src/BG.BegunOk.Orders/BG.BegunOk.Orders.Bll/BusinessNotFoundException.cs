namespace BG.BegunOk.Orders.Bll;

public sealed class BusinessNotFoundException(string message) : BusinessException(message)
{
}
