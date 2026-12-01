using LogiTrack.Core.Abstractions;
using LogiTrack.Core.Models;

namespace LogiTrack.Application.Services;

public class OrdersService(IOrderRepository repository) : IOrdersService
{
    public Task<List<Order>> GetAllAsync(CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);

    public Task<List<OrderSummary>> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        repository.GetSummariesAsync(cancellationToken);

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public Task<int> CreateAsync(Order order, CancellationToken cancellationToken = default) =>
        repository.CreateAsync(order, cancellationToken);

    public Task<bool> UpdateAsync(Order order, CancellationToken cancellationToken = default) =>
        repository.UpdateAsync(order, cancellationToken);

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);
}
