namespace ASPCoreFirstApp.Models.VM;

public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = "";
    public DateTime RentedAt { get; set; }
}