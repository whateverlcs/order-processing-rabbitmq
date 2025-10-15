using OrderProcessing.Domain.Entities;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace OrderProcessing.Infrastructure.Messaging;

public class RabbitMQService : IAsyncDisposable
{
    private readonly RabbitMQConnection _connection;
    private const string ExchangeName = "order-exchange";
    private const string RoutingKey = "order.created";

    public RabbitMQService(RabbitMQConnection connection)
    {
        _connection = connection;
    }

    public static async Task<RabbitMQService> CreateAsync()
    {
        var connection = await RabbitMQConnection.CreateAsync();
        await RabbitMQConfigurator.ConfigureAsync(connection.Channel);
        return new RabbitMQService(connection);
    }

    public async Task PublishOrderCreated(Order order)
    {
        var message = new
        {
            OrderId = order.Id,
            CustomerEmail = order.CustomerEmail,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

        await _connection.Channel.BasicPublishAsync(
            exchange: ExchangeName,
            routingKey: RoutingKey,
            body: body);
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}