using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderProcessor.Data;

namespace OrderProcessor.Services;

public class OrderProcessingService
{
    private readonly AppDbContext _context;
    private readonly ILogger<OrderProcessingService> _logger;

    public OrderProcessingService(AppDbContext context, ILogger<OrderProcessingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ProcessingResult> ProcessPendingOrdersAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Order Processing: Starting scan at {Time}", DateTime.Now);

        var pendingOrders = await _context.Orders
            .Where(o => o.OrderStatus == "Pending")
            .ToListAsync(cancellationToken);

        if (pendingOrders.Count == 0)
        {
            _logger.LogInformation("Order Processing: No pending orders found.");
            return new ProcessingResult();
        }

        _logger.LogInformation("Order Processing: Found {Count} pending orders to process.", pendingOrders.Count);

        int approved = 0, rejected = 0;

        foreach (var order in pendingOrders)
        {
            decimal requiredAdvance = order.TotalAmount * 0.35m;

            if (order.AdvancePaid >= requiredAdvance)
            {
                order.OrderStatus = "Approved";
                approved++;
                _logger.LogInformation(
                    "Order {OrderId} APPROVED - Advance: {Advance:C}, Required (35%): {Required:C}, Total: {Total:C}",
                    order.OrderId, order.AdvancePaid, requiredAdvance, order.TotalAmount);
            }
            else
            {
                order.OrderStatus = "Rejected";
                rejected++;
                _logger.LogInformation(
                    "Order {OrderId} REJECTED - Advance: {Advance:C}, Required (35%): {Required:C}, Total: {Total:C}",
                    order.OrderId, order.AdvancePaid, requiredAdvance, order.TotalAmount);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order Processing: Completed. Approved: {Approved}, Rejected: {Rejected}", approved, rejected);

        return new ProcessingResult { Approved = approved, Rejected = rejected };
    }
}

public class ProcessingResult
{
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int Total => Approved + Rejected;
}
