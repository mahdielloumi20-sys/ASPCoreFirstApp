using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Data;

public class RentalDbContext : DbContext
{
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<MembershipType> MembershipTypes => Set<MembershipType>();
    public DbSet<Rental> Rentals => Set<Rental>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.HasDefaultSchema("rental");

        // --- Relations : on refuse la suppression en cascade ---
        mb.Entity<Customer>()
            .HasOne(c => c.MembershipType)
            .WithMany()
            .HasForeignKey(c => c.MembershipTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Rental>()
            .HasOne(r => r.Customer)
            .WithMany(c => c.Rentals)
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

            
        mb.Entity<MembershipType>().HasData(
            new MembershipType { Id = 1, Name = "Standard", DiscountPercent = 0 },
            new MembershipType { Id = 2, Name = "Premium",  DiscountPercent = 10 },
            new MembershipType { Id = 3, Name = "Gold",     DiscountPercent = 20 });

        mb.Entity<Customer>().HasData(
            new Customer { Id = 1, Name = "Mahdi Elloumi",   Email = "mahdi@example.com",    MembershipTypeId = 2 },
            new Customer { Id = 2, Name = "Karim Fendri", Email = "karim@example.com", MembershipTypeId = 1 });
    }
}
