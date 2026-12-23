namespace WorkPermit.Domain.Common;

public enum ErrorCode
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4,
    Unauthorized = 5,
    Failure = 6
}

public sealed record ValidationError(string Field, string Code, string Message);

public sealed record Error(
    ErrorCode Code,
    string ErrorKey,
    string Message,
    IReadOnlyList<ValidationError>? ValidationErrors = null)
{
    public static readonly Error None = new(ErrorCode.None, string.Empty, string.Empty);

    public static Error Validation(IReadOnlyList<ValidationError> errors, string message = "Validation failed.")
        => new(ErrorCode.Validation, "Validation.Failed", message, errors);

    public static Error Validation(string field, string code, string message)
        => new(ErrorCode.Validation, code, message, [new ValidationError(field, code, message)]);

    public static Error NotFound(string errorKey, string message)
        => new(ErrorCode.NotFound, errorKey, message);

    public static Error Conflict(string errorKey, string message)
        => new(ErrorCode.Conflict, errorKey, message);

    public static Error Forbidden(string errorKey = "Auth.Forbidden", string message = "Access denied.")
        => new(ErrorCode.Forbidden, errorKey, message);

    public static Error Unauthorized(string errorKey = "Auth.Unauthorized", string message = "Authentication required.")
        => new(ErrorCode.Unauthorized, errorKey, message);

    public static Error Failure(string errorKey, string message)
        => new(ErrorCode.Failure, errorKey, message);
}
