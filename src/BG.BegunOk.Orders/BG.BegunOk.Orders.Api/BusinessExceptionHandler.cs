using BG.BegunOk.Orders.Api.Dto;
using BG.BegunOk.Orders.Bll;
using Microsoft.AspNetCore.Diagnostics;

namespace BG.BegunOk.Orders.Api;

public static class BusinessExceptionHandler
{
    public static Task OnExceptionHandler(HttpContext context)
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var errorId = RequestLoggingMiddleware.GetOrCreateErrorId(context);
        if (error is BusinessException exception)
        {
            context.Response.StatusCode = exception switch
            {
                BusinessInvalidInputException => StatusCodes.Status400BadRequest,
                BusinessNotFoundException => StatusCodes.Status404NotFound,
                BusinessConflictException => StatusCodes.Status409Conflict,
                BusinessUnavailableException => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError
            };

            return context.Response.WriteAsJsonAsync(new ErrorResponse(exception.Message), context.RequestAborted);
        }

        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(BusinessExceptionHandler));
        logger.LogError(error, "Unhandled orders API error {ErrorId} {CorrelationId}", errorId, context.TraceIdentifier);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return context.Response.WriteAsJsonAsync(new ErrorResponse("Внутренняя ошибка сервера."), context.RequestAborted);
    }
}
