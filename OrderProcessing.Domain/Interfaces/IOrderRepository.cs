using OrderProcessing.Domain.Entities;

namespace OrderProcessing.Domain.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);

    Task AddAsync(Order order);

    Task UpdateAsync(Order order);

    Task SaveChangesAsync();
}

public interface IUnitOfWork : IDisposable
{
    IOrderRepository Orders { get; }

    Task<int> SaveChangesAsync();
}