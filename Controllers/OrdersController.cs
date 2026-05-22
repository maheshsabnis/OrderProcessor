using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderProcessor.Data;
using OrderProcessor.Models;
using OrderProcessor.Services;

namespace OrderProcessor.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OrderProcessingService _processingService;

    public OrdersController(AppDbContext context, OrderProcessingService processingService)
    {
        _context = context;
        _processingService = processingService;
    }

    // POST: api/orders - Submit a single order
    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] OrderDto dto)
    {
        var order = new Order
        {
            CustomerName = dto.CustomerName,
            ItemName = dto.ItemName,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalAmount = dto.Quantity * dto.UnitPrice,
            AdvancePaid = dto.AdvancePaid,
            OrderStatus = "Pending",
            OrderDate = DateTime.Now
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrder), new { id = order.OrderId }, order);
    }

    // POST: api/orders/batch - Submit multiple orders
    [HttpPost("batch")]
    public async Task<IActionResult> CreateOrders([FromBody] List<OrderDto> dtos)
    {
        var orders = dtos.Select(dto => new Order
        {
            CustomerName = dto.CustomerName,
            ItemName = dto.ItemName,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TotalAmount = dto.Quantity * dto.UnitPrice,
            AdvancePaid = dto.AdvancePaid,
            OrderStatus = "Pending",
            OrderDate = DateTime.Now
        }).ToList();

        _context.Orders.AddRange(orders);
        await _context.SaveChangesAsync();

        return Ok(new { Message = $"{orders.Count} orders created successfully.", Orders = orders });
    }

    // GET: api/orders - Get all orders
    [HttpGet]
    public async Task<IActionResult> GetOrders()
    {
        var orders = await _context.Orders
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
        return Ok(orders);
    }

    // GET: api/orders/{id} - Get a specific order
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrder(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
            return NotFound(new { Message = $"Order with ID {id} not found." });

        return Ok(order);
    }

    // GET: api/orders/pending - Get all pending orders
    [HttpGet("pending")]
    public async Task<IActionResult> GetPendingOrders()
    {
        var orders = await _context.Orders
            .Where(o => o.OrderStatus == "Pending")
            .OrderBy(o => o.OrderDate)
            .ToListAsync();
        return Ok(orders);
    }

    // POST: api/orders/process - Trigger order processing (called by UI on timer completion)
    [HttpPost("process")]
    public async Task<IActionResult> ProcessOrders()
    {
        var result = await _processingService.ProcessPendingOrdersAsync();
        return Ok(result);
    }
}
