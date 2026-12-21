using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

namespace OrdersApi.Orders;

public sealed class OrderMetrics
{
    // The name must match the one passed to AddMeter("Orders.Domain") in the setup.
    private static readonly Meter Meter = new Meter("Orders.Domain");

    // Counter: only ever goes up. The backend turns it into "orders per minute".
    private static readonly Counter<long> OrdersPlaced = Meter.CreateCounter<long>(
        "orders.placed", unit: "{order}", description: "Orders accepted by the service.");

    // Histogram: records every value, so the backend can compute averages and percentiles.
    private static readonly Histogram<double> OrderValue = Meter.CreateHistogram<double>(
        "orders.value", unit: "USD", description: "Total value of each accepted order.");

    public OrderMetrics(ConcurrentQueue<PlaceOrderRequest> queue)
    {
        // Gauge: nothing is recorded as orders arrive. The meter calls this
        // callback whenever the backend collects, and reports whatever it returns.
        Meter.CreateObservableGauge(
            "orders.queue.depth",
            () => queue.Count,
            unit: "{order}",
            description: "Orders waiting to be processed.");
    }

    public void RecordOrder(OrderResult result)
    {
        // The attribute that lets the backend split both metrics by channel.
        KeyValuePair<string, object?> channel = new KeyValuePair<string, object?>("channel", result.Channel);
        OrdersPlaced.Add(1, channel);
        OrderValue.Record((double)result.Total, channel);
    }
}
