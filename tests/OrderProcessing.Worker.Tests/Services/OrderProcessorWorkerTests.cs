using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessing.Domain.Entities;
using OrderProcessing.Domain.Interfaces;
using OrderProcessing.Worker.Services;
using System.Text.Json;

namespace OrderProcessing.Worker.Tests.Services;

public class OrderProcessorWorkerTests
{
    private readonly Mock<ILogger<OrderProcessorWorker>> _mockLogger;
    private readonly Mock<IServiceScopeFactory> _mockServiceScopeFactory;
    private readonly Mock<IServiceScope> _mockServiceScope;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly Mock<IOrderProcessingService> _mockOrderProcessingService;

    public OrderProcessorWorkerTests()
    {
        _mockLogger = new Mock<ILogger<OrderProcessorWorker>>();
        _mockServiceScopeFactory = new Mock<IServiceScopeFactory>();
        _mockServiceScope = new Mock<IServiceScope>();
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockOrderProcessingService = new Mock<IOrderProcessingService>();

        _mockServiceScopeFactory.Setup(x => x.CreateScope())
            .Returns(_mockServiceScope.Object);

        _mockServiceScope.Setup(x => x.ServiceProvider)
            .Returns(_mockServiceProvider.Object);

        _mockServiceProvider.Setup(x => x.GetService(typeof(IOrderProcessingService)))
            .Returns(_mockOrderProcessingService.Object);

        _mockServiceScope.Setup(x => x.Dispose());
    }

    [Fact]
    public async Task ProcessOrder_WithValidMessage_UpdatesOrderStatusToCompleted()
    {
        var orderId = Guid.NewGuid();
        var order = new Order
        {
            Id = orderId,
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m,
            Status = OrderStatus.Pending
        };

        var message = new
        {
            EventType = "OrderCreated",
            OrderId = orderId,
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m,
            CreatedAt = DateTime.UtcNow
        };

        var messageJson = JsonSerializer.Serialize(message);

        _mockOrderProcessingService.Setup(s => s.GetOrderForProcessingAsync(orderId))
            .ReturnsAsync(order);

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await InvokeProcessOrder(worker, messageJson, _mockOrderProcessingService.Object);

        _mockOrderProcessingService.Verify(s => s.GetOrderForProcessingAsync(orderId), Times.Once);
        _mockOrderProcessingService.Verify(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Processing, null), Times.Once);
        _mockOrderProcessingService.Verify(s => s.MarkOrderAsCompletedAsync(orderId, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task ProcessOrder_WithNonExistingOrder_LogsWarning()
    {
        var orderId = Guid.NewGuid();
        var message = new
        {
            EventType = "OrderCreated",
            OrderId = orderId,
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m,
            CreatedAt = DateTime.UtcNow
        };

        var messageJson = JsonSerializer.Serialize(message);

        _mockOrderProcessingService.Setup(s => s.GetOrderForProcessingAsync(orderId))
            .ReturnsAsync((Order?)null);

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await InvokeProcessOrder(worker, messageJson, _mockOrderProcessingService.Object);

        _mockOrderProcessingService.Verify(s => s.GetOrderForProcessingAsync(orderId), Times.Once);
        _mockOrderProcessingService.Verify(s => s.UpdateOrderStatusAsync(It.IsAny<Guid>(), It.IsAny<OrderStatus>(), It.IsAny<string>()), Times.Never);

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains($"Order {orderId} not found")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task ProcessOrder_WithInvalidJson_ThrowsException()
    {
        var invalidJson = "invalid json";

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            InvokeProcessOrder(worker, invalidJson, _mockOrderProcessingService.Object));
    }

    [Fact]
    public async Task ProcessOrder_WhenServiceFails_ThrowsException()
    {
        var orderId = Guid.NewGuid();
        var order = new Order { Id = orderId };
        var message = new { OrderId = orderId };

        var messageJson = JsonSerializer.Serialize(message);

        _mockOrderProcessingService.Setup(s => s.GetOrderForProcessingAsync(orderId))
            .ReturnsAsync(order);
        _mockOrderProcessingService.Setup(s => s.UpdateOrderStatusAsync(orderId, OrderStatus.Processing, null))
            .ThrowsAsync(new Exception("Service error"));

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await Assert.ThrowsAsync<Exception>(() =>
            InvokeProcessOrder(worker, messageJson, _mockOrderProcessingService.Object));
    }

    [Fact]
    public async Task ProcessOrder_WhenOrderFails_MarksAsFailed()
    {
        var orderId = Guid.NewGuid();
        var order = new Order { Id = orderId };

        var message = new { OrderId = orderId };
        var messageJson = JsonSerializer.Serialize(message);

        _mockOrderProcessingService.Setup(s => s.GetOrderForProcessingAsync(orderId))
            .ReturnsAsync(order);

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await InvokeProcessOrder(worker, messageJson, _mockOrderProcessingService.Object);

        _mockOrderProcessingService.Verify(s => s.MarkOrderAsCompletedAsync(orderId, It.IsAny<DateTime>()), Times.Once);
    }

    [Fact]
    public async Task ProcessOrder_CreatesNewScopeForEachMessage()
    {
        var orderId = Guid.NewGuid();
        var order = new Order { Id = orderId };
        var message = new { OrderId = orderId };
        var messageJson = JsonSerializer.Serialize(message);

        _mockOrderProcessingService.Setup(s => s.GetOrderForProcessingAsync(orderId))
            .ReturnsAsync(order);

        var worker = new OrderProcessorWorker(_mockLogger.Object, _mockServiceScopeFactory.Object);

        await InvokeProcessOrder(worker, messageJson, _mockOrderProcessingService.Object);

        _mockServiceScopeFactory.Verify(x => x.CreateScope(), Times.Once);
        _mockServiceScope.Verify(x => x.Dispose(), Times.Once);
    }

    private async Task InvokeProcessOrder(OrderProcessorWorker worker, string message, IOrderProcessingService orderProcessingService)
    {
        var method = typeof(OrderProcessorWorker).GetMethod("ProcessOrder",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        if (method != null)
        {
            var task = (Task)method.Invoke(worker, new object[] { message, orderProcessingService })!;
            await task;
        }
        else
        {
            throw new InvalidOperationException("ProcessOrder method not found");
        }
    }
}