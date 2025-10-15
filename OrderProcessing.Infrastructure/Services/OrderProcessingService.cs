using OrderProcessing.Domain.Entities;
using OrderProcessing.Domain.Interfaces;

namespace OrderProcessing.Infrastructure.Services
{
    public class OrderProcessingService : IOrderProcessingService
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrderProcessingService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Order?> GetOrderForProcessingAsync(Guid orderId)
        {
            return await _unitOfWork.Orders.GetByIdAsync(orderId);
        }

        public async Task UpdateOrderStatusAsync(Guid orderId, OrderStatus status, string? notes = null)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                order.ProcessingNotes = notes;
                await _unitOfWork.Orders.UpdateAsync(order);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task MarkOrderAsCompletedAsync(Guid orderId, DateTime processedAt)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
            if (order != null)
            {
                order.Status = OrderStatus.Completed;
                order.ProcessedAt = processedAt;
                order.ProcessingNotes = "Order processed successfully";
                await _unitOfWork.Orders.UpdateAsync(order);
                await _unitOfWork.SaveChangesAsync();
            }
        }

        public async Task MarkOrderAsFailedAsync(Guid orderId, string error)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(orderId);
            if (order != null)
            {
                order.Status = OrderStatus.Failed;
                order.ProcessedAt = DateTime.UtcNow;
                order.ProcessingNotes = $"Failed: {error}";
                await _unitOfWork.Orders.UpdateAsync(order);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}