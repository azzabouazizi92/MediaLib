namespace MediaLib.Api.Infrastructure;

public class MediaLibException : Exception
{
    public int StatusCode { get; }

    public MediaLibException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public static MediaLibException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static MediaLibException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
    public static MediaLibException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);
    public static MediaLibException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    public static MediaLibException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}
