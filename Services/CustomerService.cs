using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.VM;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IUnitOfWork _uow;

    public CustomerService(IGenericRepository<Customer> customers,
                           IGenericRepository<MembershipType> memberships,
                           IUnitOfWork uow)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync()
    {
        var query = _customers.Query()
                              .Include(c => c.MembershipType)
                              .OrderBy(c => c.Name);

        Console.WriteLine("=== SQL Include ===");
        Console.WriteLine(query.ToQueryString());

        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<CustomerListItemVm>> GetListAsync()
    {
        var query = _customers.Query()
                              .OrderBy(c => c.Name)
                              .Select(c => new CustomerListItemVm
                              {
                                  Name = c.Name,
                                  Email = c.Email,
                                  MembershipName = c.MembershipType!.Name,
                                  DiscountPercent = c.MembershipType!.DiscountPercent
                              });

        Console.WriteLine("=== SQL Select ===");
        Console.WriteLine(query.ToQueryString());

        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync()
        => await _memberships.Query().OrderBy(m => m.Id).ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _uow.SaveRentalAsync();    
    }
    public async Task<IReadOnlyList<Customer>> GetAllAsync()
        => await _customers.Query().OrderBy(c => c.Name).ToListAsync();
    public async Task<Customer> CreateForUserAsync(string name, string? email)
    {

        var standard = await _memberships.Query().FirstOrDefaultAsync(m => m.Name == "Standard")
            ?? throw new InvalidOperationException("Le type d'abonnement 'Standard' est introuvable.");

        var customer = new Customer
        {
            Name = name.Length > 100 ? name[..100] : name,  
            Email = email,
            MembershipTypeId = standard.Id
        };

        await _customers.AddAsync(customer);
        await _uow.SaveRentalAsync();    
        return customer;                 
    }

    public async Task<bool> ExistsAsync(int id)
        => await _customers.Query().AnyAsync(c => c.Id == id);

    public async Task DeleteAsync(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        if (customer is null)
            return;

        _customers.Remove(customer);
        await _uow.SaveRentalAsync();
    }
}