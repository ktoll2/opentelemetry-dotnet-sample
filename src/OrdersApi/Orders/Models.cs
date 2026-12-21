namespace OrdersApi.Orders;

public sealed record OrderItem(string Sku, int Quantity, decimal UnitPrice);

public sealed record PlaceOrderRequest(string AccountId, string Channel, IReadOnlyList<OrderItem> Items);

public sealed record OrderResult(string Channel, decimal Total);
