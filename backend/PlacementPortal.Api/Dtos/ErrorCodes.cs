namespace PlacementPortal.Api.Dtos;

public static class ErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NicknameTaken = "NICKNAME_TAKEN";
    public const string UsernameTaken = "USERNAME_TAKEN";
    public const string GuestAccessRestricted = "GUEST_ACCESS_RESTRICTED";
    public const string Conflict = "CONFLICT";
    public const string TestExpired = "TEST_EXPIRED";
    public const string DuplicateReport = "DUPLICATE_REPORT";
    public const string AlreadyAnswered = "ALREADY_ANSWERED";
    public const string InsufficientQuestions = "INSUFFICIENT_QUESTIONS";
    public const string InternalError = "INTERNAL_ERROR";
    public const string TestNotFound = "TEST_NOT_FOUND";
    public const string AttemptNotFound = "ATTEMPT_NOT_FOUND";
    public const string AttemptInProgress = "ATTEMPT_IN_PROGRESS";
    public const string AttemptNotActive = "ATTEMPT_NOT_ACTIVE";
    public const string CodeExecutionUnavailable = "CODE_EXECUTION_UNAVAILABLE";
    public const string RateLimited = "RATE_LIMITED";
    public const string QuestionNotFound = "QUESTION_NOT_FOUND";
}
