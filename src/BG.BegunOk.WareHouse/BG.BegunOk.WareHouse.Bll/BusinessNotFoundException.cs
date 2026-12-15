namespace BG.BegunOk.WareHouse.Bll;

public sealed class BusinessNotFoundException(string message) : BusinessException(message)
{
}
