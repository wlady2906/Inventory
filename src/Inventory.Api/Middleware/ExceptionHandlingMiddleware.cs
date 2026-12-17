using Inventory.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Middleware;

/// <summary>
/// Punto único de manejo de errores. Los errores de negocio se devuelven con su mensaje;
/// los inesperados se registran con Serilog y el cliente recibe un mensaje genérico
/// más un traceId para poder buscarlo en el log.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // El cliente cerró la conexión: no es un error del servidor.
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail) = ex switch
        {
            AppException app => (app.StatusCode, "Operación no válida", app.Message),
            DbUpdateException => (409, "Conflicto de datos",
                "No se pudo guardar: los datos entran en conflicto con registros existentes."),
            _ => (500, "Error interno", "Ocurrió un error inesperado. Intenta nuevamente o contacta a soporte.")
        };

        if (status >= 500)
            logger.LogError(ex, "Error no controlado en {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogWarning("{Title}: {Detail} ({Method} {Path})", title, detail, context.Request.Method, context.Request.Path);

        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Extensions = { ["traceId"] = context.TraceIdentifier }
        });
    }
}
