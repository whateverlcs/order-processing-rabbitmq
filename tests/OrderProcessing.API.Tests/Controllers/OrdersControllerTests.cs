using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessing.API.Controllers;
using OrderProcessing.API.DTOs;
using OrderProcessing.Domain.Entities;
using OrderProcessing.Domain.Interfaces;
using OrderProcessing.Infrastructure.Messaging;

namespace OrderProcessing.API.Tests.Controllers;

public class OrdersControllerTests
{
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<RabbitMQService> _mockRabbitMQService;
    private readonly Mock<ILogger<OrdersController>> _mockLogger;
    private readonly OrdersController _controller;

    public OrdersControllerTests()
    {
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockRabbitMQService = new Mock<RabbitMQService>();
        _mockLogger = new Mock<ILogger<OrdersController>>();

        _controller = new OrdersController(
            _mockUnitOfWork.Object,
            _mockRabbitMQService.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task CreateOrder_WithValidRequest_ReturnsAcceptedResult()
    {
        var request = new CreateOrderRequest
        {
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m
        };

        var mockOrderRepository = new Mock<IOrderRepository>();
        _mockUnitOfWork.Setup(u => u.Orders).Returns(mockOrderRepository.Object);
        _mockUnitOfWork.Setup(u => u.SaveChangesAsync()).ReturnsAsync(1);

        var result = await _controller.CreateOrder(request);

        result.Should().BeOfType<AcceptedResult>();

        _mockUnitOfWork.Verify(u => u.Orders.AddAsync(It.IsAny<Order>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _mockRabbitMQService.Verify(r => r.PublishOrderCreated(It.IsAny<Order>()), Times.Once);
    }

    [Fact]
    public async Task CreateOrder_WithInvalidRequest_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest
        {
            CustomerEmail = "",
            TotalAmount = -10
        };

        _controller.ModelState.AddModelError("CustomerEmail", "Email is required");
        _controller.ModelState.AddModelError("TotalAmount", "Amount must be positive");

        var result = await _controller.CreateOrder(request);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task GetOrder_WithExistingId_ReturnsOrder()
    {
        var orderId = Guid.NewGuid();
        var order = new Order
        {
            Id = orderId,
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m,
            Status = OrderStatus.Completed
        };

        var mockOrderRepository = new Mock<IOrderRepository>();
        mockOrderRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order);
        _mockUnitOfWork.Setup(u => u.Orders).Returns(mockOrderRepository.Object);

        var result = await _controller.GetOrder(orderId);

        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult.Value.Should().BeOfType<OrderResponse>();

        var response = okResult.Value as OrderResponse;
        response.Id.Should().Be(orderId);
        response.CustomerEmail.Should().Be("test@example.com");
        response.Status.Should().Be(OrderStatus.Completed);
    }

    [Fact]
    public async Task GetOrder_WithNonExistingId_ReturnsNotFound()
    {
        var orderId = Guid.NewGuid();
        var mockOrderRepository = new Mock<IOrderRepository>();
        mockOrderRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync((Order?)null);
        _mockUnitOfWork.Setup(u => u.Orders).Returns(mockOrderRepository.Object);

        var result = await _controller.GetOrder(orderId);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task CreateOrder_WhenExceptionOccurs_ReturnsInternalServerError()
    {
        var request = new CreateOrderRequest
        {
            CustomerEmail = "test@example.com",
            TotalAmount = 100.50m
        };

        _mockUnitOfWork.Setup(u => u.Orders.AddAsync(It.IsAny<Order>()))
            .ThrowsAsync(new Exception("Database error"));

        var result = await _controller.CreateOrder(request);

        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult.StatusCode.Should().Be(500);

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception, string>>((v, t) => true)),
            Times.Once);
    }
}