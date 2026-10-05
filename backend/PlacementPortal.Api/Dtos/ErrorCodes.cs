namespace PlacementPortal.Api.Dtos;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NicknameTaken = "NICKNAME_TAKEN";
    public const string Conflict = "CONFLICT";
    public const string TestExpired = "TEST_EXPIRED";
    public const string DuplicateReport = "DUPLICATE_REPORT";
    public const string AlreadyAnswered = "ALREADY_ANSWERED";
    public const string InsufficientQuestions = "INSUFFICIENT_QUESTIONS";
    public const string InternalError = "INTERNAL_ERROR";
}
