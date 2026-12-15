namespace ASPCoreFirstApp.Models.VM;

public class RentalDetailsVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }
    public DateTime RentedAt { get; set; }
}