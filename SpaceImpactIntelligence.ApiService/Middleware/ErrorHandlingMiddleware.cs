using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace SpaceImpactIntelligence.ApiService.Middleware;

/// <summary>
/// Centralized exception-handling middleware.
///
/// Translates EF Core / MySQL provider exceptions into consistent HTTP error responses
/// while guaranteeing that a partial or duplicate response is never written.
///
/// Mapping (see design.md "API Error Responses"):
/// - Unique-index / duplicate-key violation (MySQL 1062) -> 409 Conflict
/// - Delete/update blocked by FK referential integrity (1451) -> 409 Conflict
/// - Insert/update referencing a non-existent FK (1452) -> 400 Bad Request
/// (1452 is treated as caller-supplied bad input, so 400 per design's 400/409 choice.)
/// - Any other unhandled exception -> 500 Internal Server Error
///
/// Authentication / authorization failures (401/403) are produced by the cookie-auth
/// pipeline and are intentionally NOT handled here, so generic auth responses are
/// preserved and credential specifics never leak. Domain ValidationResult
/// failures are returned directly by controllers as 400; this middleware only intervenes
/// when an exception escapes a controller.
/// </summary>
public sealed class ErrorHandlingMiddleware
{
    // MySQL server error numbers (see MySQL reference manual / MySqlConnector).
    private const int DuplicateKeyErrorNumber = 1062;        // ER_DUP_ENTRY
    private const int RowDeleteForeignKeyErrorNumber = 1451; // ER_ROW_IS_REFERENCED_2
    private const int RowAddForeignKeyErrorNumber = 1452;    // ER_NO_REFERENCED_ROW_2

    private const string GenericServerErrorMessage =
        "An unexpected error occurred while processing the request.";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DbUpdateException ex) when (TryMapMySqlException(ex, out var status, out var message))
        {
            await WriteErrorResponseAsync(context, status, message, ex);
        }
        catch (Exception ex)
        {
            await WriteErrorResponseAsync(context, StatusCodes.Status500InternalServerError, GenericServerErrorMessage, ex);
        }
    }

    private static bool TryMapMySqlException(DbUpdateException exception, out int statusCode, out string message)
    {
        if (FindMySqlException(exception) is { } mySqlException)
        {
            switch (mySqlException.Number)
            {
                case DuplicateKeyErrorNumber:
                    statusCode = StatusCodes.Status409Conflict;
                    message = "The request conflicts with existing data (a unique value is already in use).";
                    return true;

                case RowDeleteForeignKeyErrorNumber:
                    statusCode = StatusCodes.Status409Conflict;
                    message = "The resource cannot be modified or removed because other records reference it.";
                    return true;

                case RowAddForeignKeyErrorNumber:
                    statusCode = StatusCodes.Status400BadRequest;
                    message = "The request references a related resource that does not exist.";
                    return true;
            }
        }

        statusCode = default;
        message = string.Empty;
        return false;
    }

    private static MySqlException? FindMySqlException(Exception exception)
    {
        for (var current = exception.InnerException; current is not null; current = current.InnerException)
        {
            if (current is MySqlException mySqlException)
            {
                return mySqlException;
            }
        }

        return null;
    }

    private async Task WriteErrorResponseAsync(HttpContext context, int statusCode, string message, Exception exception)
    {
        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception processing {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception, "Request rejected with {StatusCode} for {Method} {Path}.", statusCode, context.Request.Method, context.Request.Path);
        }

        // Never write a partial or duplicate body: if the response has already started,
        // the headers/body are committed and we can only let the exception surface.
        if (context.Response.HasStarted)
        {
            _logger.LogWarning("Response already started; unable to write error body for {Method} {Path}.", context.Request.Method, context.Request.Path);
            throw exception;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new ErrorResponse(message), SerializerOptions);
        await context.Response.WriteAsync(payload);
    }

    /// <summary>
    /// Consistent JSON error body. <see cref="Fields"/> lists offending field names when applicable
    /// (empty for provider/server errors that are not field-scoped).
    /// </summary>
    private sealed record ErrorResponse(string Error, IReadOnlyList<string> Fields)
    {
        public ErrorResponse(string error) : this(error, Array.Empty<string>())
        {
        }
    }
}
