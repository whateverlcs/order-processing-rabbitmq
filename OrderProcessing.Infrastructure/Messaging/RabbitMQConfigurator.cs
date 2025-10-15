using RabbitMQ.Client;

namespace OrderProcessing.Infrastructure.Messaging;

public static class RabbitMQConfigurator
{
    private const string ExchangeName = "order-exchange";
    private const string QueueName = "order-processing-queue";
    private const string RoutingKey = "order.created";

    public static async Task ConfigureAsync(IChannel channel)
    {
        // Exchange
        await channel.ExchangeDeclareAsync(
            exchange: ExchangeName,
            type: ExchangeType.Direct,
            durable: true);

        // Queue
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);

        // Binding
        await channel.QueueBindAsync(
            queue: QueueName,
            exchange: ExchangeName,
            routingKey: RoutingKey);
    }
}