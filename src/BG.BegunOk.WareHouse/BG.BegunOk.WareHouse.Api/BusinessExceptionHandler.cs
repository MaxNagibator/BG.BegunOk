using BG.BegunOk.WareHouse.Api.Dto;
using BG.BegunOk.WareHouse.Bll;
using Microsoft.AspNetCore.Diagnostics;

namespace BG.BegunOk.WareHouse.Api;

public static class BusinessExceptionHandler
{
    public static Task OnExceptionHandler(HttpContext context)
    {
        if (context.Features.Get<IExceptionHandlerFeature>()?.Error is BusinessException exception)
        {
            context.Response.StatusCode = exception switch
            {
                BusinessInvalidInputException => StatusCodes.Status400BadRequest,
                BusinessNotFoundException => StatusCodes.Status404NotFound,
                BusinessConflictException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError
            };

            return context.Response.WriteAsJsonAsync(new ErrorResponse(exception.Message), context.RequestAborted);
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return context.Response.WriteAsJsonAsync(new ErrorResponse("Внутренняя ошибка сервера."), context.RequestAborted);
    }
}
