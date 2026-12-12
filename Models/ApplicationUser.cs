using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ASPCoreFirstApp.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    public int? CustomerId { get; set; }
}