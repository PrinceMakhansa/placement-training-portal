namespace PlacementPortal.Api.Common;

public class ApiException : Exception
{
    public string Code { get; }
    public int StatusCode { get; }

    public ApiException(string code, string message, int statusCode) : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    public ApiException(int statusCode, string code, string? message = null) : base(message ?? code)
    {
        Code = code;
        StatusCode = statusCode;
    }
}
