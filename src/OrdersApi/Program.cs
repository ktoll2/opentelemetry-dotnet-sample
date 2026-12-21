using System.Collections.Concurrent;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OrdersApi.Orders;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ConcurrentQueue<PlaceOrderRequest>>();
builder.Services.AddSingleton<IOrderService, OrderService>();
builder.Services.AddSingleton<OrderMetrics>();
builder.Services.AddSingleton<OrderHandler>();
builder.Services.AddHostedService<OrderQueueWorker>();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService("orders-api", serviceVersion: "1.4.2"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddSource("Orders.Domain")
        .AddOtlpExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddMeter("Orders.Domain")
        .AddOtlpExporter())
    .WithLogging(logging => logging
        .AddOtlpExporter());

WebApplication app = builder.Build();

app.MapPost("/orders", async (PlaceOrderRequest request, OrderHandler handler, CancellationToken cancellationToken) =>
{
    try
    {
        OrderResult result = await handler.PlaceOrderAsync(request, cancellationToken);
        return Results.Ok(result);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();
