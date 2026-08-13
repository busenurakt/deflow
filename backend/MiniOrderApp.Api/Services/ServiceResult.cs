namespace MiniOrderApp.Api.Services;

public sealed record ServiceResult<T>(T? Value, string? ErrorMessage, ServiceErrorType? ErrorType)
{
    public bool Succeeded => ErrorMessage is null;

    public static ServiceResult<T> Success(T value) => new(value, null, null);

    public static ServiceResult<T> Failure(string errorMessage, ServiceErrorType errorType) =>
        new(default, errorMessage, errorType);
}

public enum ServiceErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden
}
