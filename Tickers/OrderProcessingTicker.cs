using Microsoft.Extensions.DependencyInjection;
using OrderProcessor.Services;
using TickerQ.Utilities.Base;

namespace OrderProcessor.Tickers;

public class OrderProcessingTicker
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OrderProcessingTicker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    [TickerFunction("ProcessPendingOrders")]
    public async Task ProcessPendingOrders(TickerFunctionContext context, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<OrderProcessingService>();
        await service.ProcessPendingOrdersAsync(cancellationToken);
    }
}
