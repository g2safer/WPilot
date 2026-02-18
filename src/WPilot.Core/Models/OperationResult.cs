namespace WPilot.Core.Models;

/// <summary>
/// 操作結果を表すモデル
/// </summary>
public class OperationResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public object? Data { get; set; }
    public string? ErrorDetails { get; set; }

    public static OperationResult Ok(string? message = null, object? data = null)
    {
        return new OperationResult
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    public static OperationResult Fail(string message, string? errorDetails = null)
    {
        return new OperationResult
        {
            Success = false,
            Message = message,
            ErrorDetails = errorDetails
        };
    }
}

/// <summary>
/// 型付き操作結果
/// </summary>
public class OperationResult<T> : OperationResult
{
    public new T? Data
    {
        get => (T?)base.Data;
        set => base.Data = value;
    }

    public static OperationResult<T> Ok(T data, string? message = null)
    {
        return new OperationResult<T>
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    public static new OperationResult<T> Fail(string message, string? errorDetails = null)
    {
        return new OperationResult<T>
        {
            Success = false,
            Message = message,
            ErrorDetails = errorDetails
        };
    }
}
