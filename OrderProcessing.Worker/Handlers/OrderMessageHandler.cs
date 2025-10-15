using System.Text.Json;

namespace OrderProcessing.Worker.Handlers;

public class OrderMessageHandler
{
    private readonly ILogger<OrderMessageHandler> _logger;

    public OrderMessageHandler(ILogger<OrderMessageHandler> logger)
    {
        _logger = logger;
    }

    public async Task<bool> HandleMessageAsync(string message)
    {
        try
        {
            var orderData = JsonSerializer.Deserialize<OrderMessage>(message);
            if (orderData == null)
            {
                _logger.LogError("Failed to deserialize message");
                return false;
            }

            _logger.LogInformation($"Processing order {orderData.OrderId} for {orderData.CustomerEmail}");

            // Lógica de processamento aqui
            await Task.Delay(1000); // Simula trabalho

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling order message");
            return false;
        }
    }
}

public record OrderMessage(Guid OrderId, string CustomerEmail, decimal TotalAmount, DateTime CreatedAt);