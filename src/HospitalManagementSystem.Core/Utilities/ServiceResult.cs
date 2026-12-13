namespace HospitalManagementSystem.Utilities;

/// <summary>
/// Standard outcome for service operations that do not return data.
/// </summary>
public class ServiceResult
{
    protected ServiceResult(bool success, string errorMessage)
    {
        Success = success;
        ErrorMessage = errorMessage;
    }

    public bool Success { get; }
    public string ErrorMessage { get; }

    public static ServiceResult Ok() => new(true, string.Empty);
    public static ServiceResult Fail(string message) => new(false, message);
}

/// <summary>
/// Standard outcome for service operations that return a value on success.
/// </summary>
public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool success, string errorMessage, T? data)
        : base(success, errorMessage)
    {
        Data = data;
    }

    public T? Data { get; }

    public static ServiceResult<T> Ok(T data) => new(true, string.Empty, data);
    public new static ServiceResult<T> Fail(string message) => new(false, message, default);
}
