using RabbitMQ.Client;

namespace OrderProcessing.Infrastructure.Messaging;

public class RabbitMQConnection : IAsyncDisposable
{
    public IChannel Channel { get; }
    public IConnection Connection { get; }
    public bool IsConnected => Connection?.IsOpen == true && Channel?.IsOpen == true;

    private RabbitMQConnection(IConnection connection, IChannel channel)
    {
        Connection = connection;
        Channel = channel;
    }

    public static async Task<RabbitMQConnection> CreateAsync()
    {
        var factory = new ConnectionFactory()
        {
            HostName = "localhost",
            UserName = "admin",
            Password = "password",
            Port = 5672
        };

        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();

        return new RabbitMQConnection(connection, channel);
    }

    public async ValueTask DisposeAsync()
    {
        if (Channel != null && Channel.IsOpen)
            await Channel.CloseAsync();

        if (Connection != null && Connection.IsOpen)
            await Connection.CloseAsync();
    }
}