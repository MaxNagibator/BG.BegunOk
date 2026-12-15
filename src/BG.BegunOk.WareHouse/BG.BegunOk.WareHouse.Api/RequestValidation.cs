using System.ComponentModel.DataAnnotations;

namespace BG.BegunOk.WareHouse.Api;

public static class RequestValidation
{
    public static bool IsValid(object request)
    {
        return Validator.TryValidateObject(request, new ValidationContext(request), null, validateAllProperties: true);
    }
}
