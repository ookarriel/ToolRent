using System.Diagnostics;

namespace ToolRent.Api.Middleware;

/// <summary>
/// Middleware propio de la API: registra cada petición (método, ruta,
/// código de estado y duración). Se usa para trazabilidad y debugging.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await _next(context); // pasa la petición al siguiente middleware
        }
        finally
        {
            sw.Stop();
            _logger.LogInformation(
                "{Metodo} {Ruta} → {Codigo} ({Ms} ms)",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds);
        }
    }
}
