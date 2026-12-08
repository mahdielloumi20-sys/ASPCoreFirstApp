namespace ASPCoreFirstApp.Repositories;

public interface IUnitOfWork
{
    Task<int> SaveCatalogAsync();
    Task<int> SaveRentalAsync();
}