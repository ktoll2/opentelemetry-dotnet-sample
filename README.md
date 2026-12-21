# OpenTelemetry in .NET: sample project

Reference code for the blog post *Observability With OpenTelemetry in .NET*. It is a small ASP.NET Core minimal API (`orders-api`) that emits traces, metrics, and logs over OTLP, using the snippets from the post.

By default the app sends straight to a local Aspire Dashboard, so you can see its telemetry. A Collector is optional. It is only needed to try the post's tail sampling example, and it is covered in its own section below.

Targets .NET 11 (`net11.0`), with OpenTelemetry packages 1.22.0. Built and run with .NET SDK 11.0.100.

## Shortcuts

A [`Makefile`](Makefile) wraps the common commands. Run `make help` to list them.

| Command | What it does |
| --- | --- |
| `make up` / `make down` | Start the Aspire Dashboard, or stop everything |
| `make run` | Run the app on port 5248 with a one-second metric export interval |
| `make send COUNT=100` | Send a batch of mixed web and mobile orders, some failing |

Add `COLLECTOR=1` to `make up` and `make run` to use the optional Collector, as described below. [`orders.http`](src/OrdersApi/orders.http) has single requests to try by hand.

## Where each snippet lives

| Post section | File |
| --- | --- |
| Setup (`AddOpenTelemetry`, `WithTracing`, `WithMetrics`, `WithLogging`) | [`Program.cs`](src/OrdersApi/Program.cs) |
| Custom span, `AddException` | [`Orders/OrderHandler.cs`](src/OrdersApi/Orders/OrderHandler.cs) |
| Counter, histogram, gauge, `channel` attribute | [`Orders/OrderMetrics.cs`](src/OrdersApi/Orders/OrderMetrics.cs) |
| Log line correlated with the trace | [`Orders/OrderHandler.cs`](src/OrdersApi/Orders/OrderHandler.cs) |
| Tail sampling policy (optional Collector) | [`collector/otel-collector-config.yaml`](collector/otel-collector-config.yaml) |

The sample enables only the instrumentation it uses. The post's setup also shows HTTP client and SQL client instrumentation, which this app has no outgoing calls or database to exercise. `IOrderService`, the models, and `OrderQueueWorker` are small stand-ins so the example runs. The worker drains an in-memory queue slowly so the `orders.queue.depth` gauge has something to report.

## Run it

```bash
cd src/OrdersApi
dotnet run
```

Place an order:

```bash
curl -X POST http://localhost:5248/orders \
  -H 'Content-Type: application/json' \
  -d '{"accountId":"acct-1","channel":"web","items":[{"sku":"A","quantity":2,"unitPrice":19.5}]}'
```

An order with an empty `items` list returns 400 and records the exception on the `PlaceOrder` span.

[`orders.http`](src/OrdersApi/orders.http) has ready-made requests for these cases: web and mobile orders, a large order, and the empty one. Open it in VS Code with the REST Client extension, in Rider, or in Visual Studio.

`dotnet run` listens on port 5248, set in `Properties/launchSettings.json`. Set `ASPNETCORE_URLS` to choose another.

## View the telemetry locally

[`docker-compose.yml`](docker-compose.yml) starts the standalone [.NET Aspire Dashboard](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/dashboard/standalone), which receives OTLP and shows traces, metrics, and logs.

```bash
docker compose up -d
```

Then run the app as above and open http://localhost:18888. The exporters default to `http://localhost:4317`, which the compose file maps to the dashboard, so no environment variables are needed. Set `OTEL_METRIC_EXPORT_INTERVAL=1000` to see metrics within a second.

What to look at:

- **Traces:** each request is a `POST /orders` span with a `PlaceOrder` span inside it. A failed order shows the error status and an `exception` event with the stack trace.
- **Structured logs:** the "Order accepted" lines carry a trace link that opens the matching trace.
- **Metrics:** under `Orders.Domain`, `orders.placed`, `orders.value`, and `orders.queue.depth`. The `channel` filter splits the first two, and the histogram graph shows percentiles.

Send requests from [`orders.http`](src/OrdersApi/orders.http) or run `make send` to generate data. Stop the dashboard with `make down`.

The dashboard runs with anonymous access on localhost-only ports, so use it for local work only.

## Optional: tail sampling with the Collector

You can skip this section. The sample works without a Collector, and everything above uses the dashboard directly.

The compose file also has a Collector, behind a `collector` profile so it does not start by default. It applies the `tail_sampling` policy from [`collector/otel-collector-config.yaml`](collector/otel-collector-config.yaml) and forwards what it keeps to the dashboard. It runs the contrib distribution, which includes that processor.

```bash
make up COLLECTOR=1
make run COLLECTOR=1
make send COUNT=100
```

`make run COLLECTOR=1` points the exporters at the Collector on port 14317. The app does no sampling of its own, so the Collector sees every trace and decides. After the 10 second `decision_wait`, the dashboard shows every trace with an error and about 10% of the rest. Compare with `make run`, where the dashboard receives every trace directly.

The app deliberately has no head sampler. If you add one, a trace it drops never reaches the Collector.

## Send telemetry somewhere else

The exporters use the standard OTLP environment variables, so you can point them at any OTLP endpoint. For example, to use the dashboard's HTTP port (4318) instead of gRPC:

```bash
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4318 \
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf \
dotnet run
```

Add `OTEL_METRIC_EXPORT_INTERVAL=1000` to see metrics after one second instead of the default sixty.

## Notes

- The service version `1.4.2` and the `USD` unit are placeholders.


