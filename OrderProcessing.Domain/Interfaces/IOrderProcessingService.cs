using OrderProcessing.Domain.Entities;

namespace OrderProcessing.Domain.Interfaces
{
    public interface IOrderProcessingService
    {
        Task<Order?> GetOrderForProcessingAsync(Guid orderId);

        Task UpdateOrderStatusAsync(Guid orderId, OrderStatus status, string? notes = null);

        Task MarkOrderAsCompletedAsync(Guid orderId, DateTime processedAt);

        Task MarkOrderAsFailedAsync(Guid orderId, string error);
    }
}