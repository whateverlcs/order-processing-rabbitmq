using OrderProcessing.Domain.Entities;
using OrderProcessing.Domain.Interfaces;
using OrderProcessing.Infrastructure.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace OrderProcessing.Worker.Services;

public class OrderProcessorWorker : BackgroundService
{
    private readonly ILogger<OrderProcessorWorker> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private RabbitMQConnection? _connection;

    public OrderProcessorWorker(
        ILogger<OrderProcessorWorker> logger,
        IServiceScopeFactory serviceScopeFactory)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _connection = await RabbitMQConnection.CreateAsync();

        var consumer = new AsyncEventingBasicConsumer(_connection.Channel);

        consumer.ReceivedAsync += async (model, args) =>
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var orderProcessingService = scope.ServiceProvider.GetRequiredService<IOrderProcessingService>();

            var body = args.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);

            try
            {
                _logger.LogInformation($"Received: {message}");
                await ProcessOrder(message, orderProcessingService);
                await _connection.Channel.BasicAckAsync(args.DeliveryTag, false);
                _logger.LogInformation("Successfully processed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing");
                await _connection.Channel.BasicNackAsync(args.DeliveryTag, false, true);
            }
        };

        await _connection.Channel.BasicConsumeAsync(
            queue: "order-processing-queue",
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation("Worker listening to messages...");

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task ProcessOrder(string message, IOrderProcessingService orderProcessingService)
    {
        var orderData = JsonSerializer.Deserialize<OrderMessage>(message);
        if (orderData == null) return;

        var order = await orderProcessingService.GetOrderForProcessingAsync(orderData.OrderId);
        if (order == null)
        {
            _logger.LogWarning($"Order {orderData.OrderId} not found");
            return;
        }

        await orderProcessingService.UpdateOrderStatusAsync(order.Id, OrderStatus.Processing);
        await Task.Delay(Random.Shared.Next(2000, 5000)); // Simula trabalho

        var success = Random.Shared.Next(0, 10) < 9;
        if (success)
        {
            await orderProcessingService.MarkOrderAsCompletedAsync(order.Id, DateTime.UtcNow);
        }
        else
        {
            await orderProcessingService.MarkOrderAsFailedAsync(order.Id, "Payment failure");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Worker...");
        if (_connection != null)
            await _connection.DisposeAsync();
        await base.StopAsync(cancellationToken);
    }
}

public record OrderMessage(Guid OrderId, string CustomerEmail, decimal TotalAmount, DateTime CreatedAt);