namespace ASPCoreFirstApp.Services;

public record ServiceResult(bool Success, string? Error = null, bool IsNotFound = false)
{
    public static ServiceResult Ok() => new(true);
    public static ServiceResult Fail(string error) => new(false, error);
    public static ServiceResult NotFound() => new(false, null, true);
}