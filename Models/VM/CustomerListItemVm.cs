namespace ASPCoreFirstApp.Models.VM;

public class CustomerListItemVm
{
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string MembershipName { get; set; } = "";
    public int DiscountPercent { get; set; }
}