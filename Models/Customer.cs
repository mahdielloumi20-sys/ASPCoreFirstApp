using System.ComponentModel.DataAnnotations;

namespace ASPCoreFirstApp.Models;

public class Customer
{
    public int Id { get; set; }
    [Required, StringLength(100)]
    public string Name { get; set; } = "";
    [EmailAddress]
    public string? Email { get; set; }

    public int MembershipTypeId { get; set; }                 // FK
    public MembershipType? MembershipType { get; set; }       // navigation vers le parent
    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();  // navigation vers les enfants
}