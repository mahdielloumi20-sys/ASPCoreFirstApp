namespace ASPCoreFirstApp.Services;

public record RentalResult(bool Success, string? Error = null)
{
    public static RentalResult Ok() => new(true);
    public static RentalResult Fail(string error) => new(false, error);
}