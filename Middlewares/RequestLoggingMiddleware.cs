using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Pr1.MinWebService.Services;

namespace Pr1.MinWebService.Middlewares;

/// <summary>
/// Пишет в журнал входящий запрос и сформированный ответ.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        var requestId = RequestId.GetOrCreate(context);

        _logger.LogInformation(
            "Запрос получен. requestId={RequestId} method={Method} path={Path} query={Query}",
            requestId,
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            context.Request.QueryString.Value ?? string.Empty);

        try
        {
            await _next(context);
        }
        finally
        {
            _logger.LogInformation(
                "Ответ сформирован. requestId={RequestId} status={Status} contentType={ContentType}",
                requestId,
                context.Response.StatusCode,
                context.Response.ContentType ?? string.Empty);
        }
    }
}
