using System.Diagnostics;
using System.Text;

namespace Samadhan.API.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses with timing information.
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        // Store original body stream
        var originalBodyStream = context.Response.Body;

        // Log request
        await LogRequestAsync(context);

        // Create a new memory stream for response body
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            // Call next middleware
            await _next(context);

            // Log response
            stopwatch.Stop();
            await LogResponseAsync(context, stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            // Copy response body to original stream
            await responseBody.CopyToAsync(originalBodyStream);
            context.Response.Body = originalBodyStream;
        }
    }

    private async Task LogRequestAsync(HttpContext context)
    {
        var request = context.Request;

        // Enable body reading multiple times
        request.EnableBuffering();

        var body = "";
        if (request.ContentLength > 0 && request.ContentLength < 10000) // Limit to avoid logging large files
        {
            using var reader = new StreamReader(request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            body = await reader.ReadToEndAsync();
            request.Body.Position = 0;
        }

        _logger.LogInformation(
            "Request: {Method} {Path} | User: {User} | Body: {Body}",
            request.Method,
            request.Path,
            context.User?.Identity?.Name ?? "Anonymous",
            body.Length > 0 ? body : "[No body]"
        );
    }

    private async Task LogResponseAsync(HttpContext context, long elapsedMs)
    {
        var response = context.Response;
        var responseBody = "";

        if (response.ContentLength > 0 && response.ContentLength < 10000) // Limit to avoid logging large files
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            using var reader = new StreamReader(response.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
            responseBody = await reader.ReadToEndAsync();
            response.Body.Seek(0, SeekOrigin.Begin);
        }

        _logger.LogInformation(
            "Response: {StatusCode} | Path: {Path} | Duration: {ElapsedMs}ms | Body: {Body}",
            response.StatusCode,
            context.Request.Path,
            elapsedMs,
            responseBody.Length > 0 ? responseBody : "[No body]"
        );
    }
}