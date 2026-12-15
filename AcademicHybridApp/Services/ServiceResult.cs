namespace AcademicHybridApp.Services;

// CUD operation tanpa data
public class ServiceResult
{
    public bool IsSuccess { get; init; }
    public string Message { get; init; } = string.Empty;
    public int? StatusCode { get; init; }
    public bool IsNetworkError { get; init; }

    public static ServiceResult Success(string message = "", int? statusCode = null) =>
        new() { IsSuccess = true, Message = message, StatusCode = statusCode };

    public static ServiceResult Failure(string message, int? statusCode = null, bool isNetworkError = false) =>
        new() { IsSuccess = false, Message = message, StatusCode = statusCode, IsNetworkError = isNetworkError };
}

// Hasil operasi yang membawa data (ambil daftar/detail)
public class ServiceResult<T>
{
    public bool IsSuccess { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public int? StatusCode { get; init; }
    public bool IsNetworkError { get; init; }

    public static ServiceResult<T> Success(T data, string message = "", int? statusCode = null) =>
        new() { IsSuccess = true, Data = data, Message = message, StatusCode = statusCode };

    public static ServiceResult<T> Failure(string message, int? statusCode = null, bool isNetworkError = false) =>
        new() { IsSuccess = false, Message = message, StatusCode = statusCode, IsNetworkError = isNetworkError };
}
