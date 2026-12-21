using System.Collections.Concurrent;

namespace OrdersApi.Orders;

public interface IOrderService
{
    Task<OrderResult> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// In-memory stand-in for the real order logic. Accepted orders are placed on a queue
/// that <see cref="OrderQueueWorker"/> drains, which is what the queue-depth gauge observes.
/// </summary>
public sealed class OrderService : IOrderService
{
    private readonly ConcurrentQueue<PlaceOrderRequest> _queue;

    public OrderService(ConcurrentQueue<PlaceOrderRequest> queue)
    {
        _queue = queue;
    }

    public Task<OrderResult> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0)
        {
            throw new ArgumentException("An order needs at least one item.", nameof(request));
        }

        decimal total = request.Items.Sum(item => item.Quantity * item.UnitPrice);
        _queue.Enqueue(request);

        return Task.FromResult(new OrderResult(request.Channel, total));
    }
}
