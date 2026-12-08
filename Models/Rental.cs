namespace ASPCoreFirstApp.Models;

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; }        // référence LOGIQUE : Movie est dans une autre base
    public int CustomerId { get; set; }     // FK
    public Customer? Customer { get; set; } // navigation
    public DateTime RentedAt { get; set; } = DateTime.UtcNow;
}