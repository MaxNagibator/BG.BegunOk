namespace BG.BegunOk.Orders.Bll;

public sealed class BusinessInvalidInputException(string message) : BusinessException(message)
{
}
