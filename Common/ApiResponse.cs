namespace TaskManagementAPI.Common;

public class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IEnumerable<string>? Errors { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse<T> Ok(T data, string message = "Success") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors };

    public static ApiResponse<T> Created(T data, string message = "Resource created successfully") =>
        new() { Success = true, Message = message, Data = data };
}

public class ApiResponse : ApiResponse<object>
{
    public static ApiResponse<object> NoContent(string message = "Operation successful") =>
        new() { Success = true, Message = message };
}
