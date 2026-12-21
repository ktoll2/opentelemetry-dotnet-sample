using System.Diagnostics;

namespace OrdersApi.Orders;

public sealed class OrderHandler
{
    // The name must match the one passed to AddSource("Orders.Domain") in the setup.
    private static readonly ActivitySource ActivitySource = new ActivitySource("Orders.Domain");

    private readonly IOrderService _orderService;
    private readonly OrderMetrics _orderMetrics;
    private readonly ILogger<OrderHandler> _logger;

    public OrderHandler(IOrderService orderService, OrderMetrics orderMetrics, ILogger<OrderHandler> logger)
    {
        _orderService = orderService;
        _orderMetrics = orderMetrics;
        _logger = logger;
    }

    public async Task<OrderResult> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        using Activity? activity = ActivitySource.StartActivity("PlaceOrder");
        activity?.SetTag("order.item_count", request.Items.Count);
        activity?.SetTag("account.id", request.AccountId);

        try
        {
            OrderResult result = await _orderService.PlaceAsync(request, cancellationToken);
            _orderMetrics.RecordOrder(result);

            _logger.LogInformation(
                "Order accepted for account {AccountId} with {ItemCount} items",
                request.AccountId, request.Items.Count);

            return result;
        }
        catch (Exception ex)
        {
            activity?.AddException(ex);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }
}
