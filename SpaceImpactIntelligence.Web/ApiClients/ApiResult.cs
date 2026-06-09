namespace SpaceImpactIntelligence.Web.ApiClients;

/// <summary>
/// Classifies the outcome of a typed API client call so controllers can translate
/// it into user-facing error indications.
/// </summary>
public enum ApiStatus
{
    /// <summary>HTTP 200/201/204 — the call succeeded.</summary>
    Success,

    /// <summary>HTTP 400 — the request was rejected by validation; <see cref="ApiResult{T}.FieldErrors"/> lists the offending fields.</summary>
    ValidationError,

    /// <summary>HTTP 404 — the requested resource does not exist.</summary>
    NotFound,

    /// <summary>HTTP 401 — the caller is not authenticated.</summary>
    Unauthorized,

    /// <summary>HTTP 403 — the caller is authenticated but lacks permission.</summary>
    Forbidden,

    /// <summary>A transport-level failure or an unexpected/unhandled status code.</summary>
    TransportError
}

/// <summary>
/// The result of an API client call. Distinguishes success, validation failure,
/// not-found, auth/authz failure, and transport failure, optionally carrying a payload,
/// validation field errors, and an error message.
/// </summary>
public sealed class ApiResult<T>
{
    public ApiStatus Status { get; }

    /// <summary>Deserialized payload, present only when <see cref="IsSuccess"/> is true and the response had a body.</summary>
    public T? Value { get; }

    /// <summary>Human-readable error message for non-success outcomes (null on success).</summary>
    public string? ErrorMessage { get; }

    /// <summary>Field names that failed validation (populated for <see cref="ApiStatus.ValidationError"/>).</summary>
    public IReadOnlyList<string> FieldErrors { get; }

    private ApiResult(ApiStatus status, T? value, string? errorMessage, IReadOnlyList<string>? fieldErrors)
    {
        Status = status;
        Value = value;
        ErrorMessage = errorMessage;
        FieldErrors = fieldErrors ?? Array.Empty<string>();
    }

    public bool IsSuccess => Status == ApiStatus.Success;

    public static ApiResult<T> Success(T? value) =>
        new(ApiStatus.Success, value, null, null);

    public static ApiResult<T> ValidationError(string? message, IReadOnlyList<string>? fieldErrors) =>
        new(ApiStatus.ValidationError, default, message ?? "The submitted data is invalid.", fieldErrors);

    public static ApiResult<T> NotFound(string? message) =>
        new(ApiStatus.NotFound, default, message ?? "The requested resource was not found.", null);

    public static ApiResult<T> Unauthorized(string? message) =>
        new(ApiStatus.Unauthorized, default, message ?? "Authentication is required.", null);

    public static ApiResult<T> Forbidden(string? message) =>
        new(ApiStatus.Forbidden, default, message ?? "You do not have permission to perform this action.", null);

    public static ApiResult<T> TransportError(string? message) =>
        new(ApiStatus.TransportError, default, message ?? "The request to the API could not be completed.", null);
}
