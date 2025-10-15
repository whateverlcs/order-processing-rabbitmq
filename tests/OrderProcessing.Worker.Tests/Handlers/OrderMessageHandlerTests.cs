using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessing.Worker.Handlers;

namespace OrderProcessing.Worker.Tests.Handlers;

public class OrderMessageHandlerTests
{
    private readonly Mock<ILogger<OrderMessageHandler>> _mockLogger;
    private readonly OrderMessageHandler _handler;

    public OrderMessageHandlerTests()
    {
        _mockLogger = new Mock<ILogger<OrderMessageHandler>>();
        _handler = new OrderMessageHandler(_mockLogger.Object);
    }

    [Fact]
    public async Task HandleMessageAsync_WithValidMessage_ReturnsTrue()
    {
        var validMessage = """{"OrderId":"12345678-1234-1234-1234-123456789012","CustomerEmail":"test@example.com","TotalAmount":100.50,"CreatedAt":"2024-01-15T10:30:00Z"}""";

        var result = await _handler.HandleMessageAsync(validMessage);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task HandleMessageAsync_WithInvalidJson_ReturnsFalse()
    {
        var invalidMessage = "invalid json";

        var result = await _handler.HandleMessageAsync(invalidMessage);

        result.Should().BeFalse();

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Failed to deserialize message")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception, string>>((v, t) => true)),
            Times.Once);
    }

    [Fact]
    public async Task HandleMessageAsync_WithNullMessage_ReturnsFalse()
    {
        string nullMessage = null!;

        var result = await _handler.HandleMessageAsync(nullMessage);

        result.Should().BeFalse();
    }
}