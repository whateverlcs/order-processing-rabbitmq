namespace OrderProcessing.API.DTOs;

public class CreateOrderRequest
{
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}