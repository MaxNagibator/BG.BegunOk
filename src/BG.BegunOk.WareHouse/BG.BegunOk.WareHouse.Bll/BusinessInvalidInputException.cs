namespace BG.BegunOk.WareHouse.Bll;

public sealed class BusinessInvalidInputException(string message) : BusinessException(message)
{
}
