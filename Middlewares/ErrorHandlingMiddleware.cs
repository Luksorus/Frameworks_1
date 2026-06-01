using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pr1.MinWebService.Domain;
using Pr1.MinWebService.Errors;
using Pr1.MinWebService.Services;

namespace Pr1.MinWebService.Middlewares;

/// <summary>
/// Единая обработка ошибок и формирование согласованных ответов.
/// </summary>
public sealed class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public ErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<ErrorHandlingMiddleware> logger,
        IOptions<JsonOptions> jsonOptions)
    {
        _next = next;
        _logger = logger;
        _jsonOptions = jsonOptions.Value.SerializerOptions;
    }

    public async Task Invoke(HttpContext context)
    {
        // Гарантируем идентификатор запроса даже при сбое ранних шагов
        var requestId = RequestId.GetOrCreate(context);

        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException ex)
        {
            _logger.LogWarning(ex, "Некорректный HTTP-запрос. requestId={RequestId}", requestId);
            await WriteError(context, 400, "invalid_request", "Тело запроса должно быть корректным JSON в UTF-8", requestId, _jsonOptions);
        }
        catch (DomainException ex)
        {
            _logger.LogWarning(ex, "Ошибка предметной области. requestId={RequestId}", requestId);
            await WriteError(context, ex.StatusCode, ex.Code, ex.Message, requestId, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Непредвиденная ошибка. requestId={RequestId}", requestId);
            await WriteError(context, 500, "internal_error", "Внутренняя ошибка сервера", requestId, _jsonOptions);
        }
    }

    private static async Task WriteError(
        HttpContext context,
        int statusCode,
        string code,
        string message,
        string requestId,
        JsonSerializerOptions jsonOptions)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers[RequestId.HeaderName] = requestId;

        var payload = new ErrorResponse(code, message, requestId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, jsonOptions));
    }
}
