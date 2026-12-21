using System.Collections.Concurrent;

namespace OrdersApi.Orders;

/// <summary>Drains the order queue slowly so the queue-depth gauge has something to show.</summary>
public sealed class OrderQueueWorker : BackgroundService
{
    private readonly ConcurrentQueue<PlaceOrderRequest> _queue;

    public OrderQueueWorker(ConcurrentQueue<PlaceOrderRequest> queue)
    {
        _queue = queue;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            _queue.TryDequeue(out PlaceOrderRequest? _);
        }
    }
}
