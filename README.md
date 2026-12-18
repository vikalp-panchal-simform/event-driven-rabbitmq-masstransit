# Event-driven order management

Three services share one RabbitMQ broker. Placing an order publishes a message. Payment and inventory each handle that message and publish a result. The order row becomes `Completed` or `Failed` when both results are in.

## Flow

```mermaid
sequenceDiagram
    participant API as Order API
    participant MQ as RabbitMQ
    participant Pay as Payment
    participant Inv as Inventory

    API->>MQ: OrderPlaced
    MQ->>Pay: OrderPlaced
    MQ->>Inv: OrderPlaced
    Pay->>MQ: PaymentApproved or PaymentDeclined
    Inv->>MQ: StockReserved or StockRejected
    MQ->>API: result messages
    API->>API: orders row becomes Completed or Failed
```

`POST /api/orders` returns immediately with status `Submitted`. Payment and stock are still `Pending` at that moment. Poll `GET /api/orders/{id}` until `status` is `Completed` or `Failed`.

Both workers receive the same `OrderPlaced` message, so a declined payment can still reserve stock. This demo does not refund or restock.

## Tables

One business table per service:

| Database | Table | What it stores |
| --- | --- | --- |
| `orderdb` | `orders` | The order, plus `payment_status` and `stock_status` |
| `paymentdb` | `payments` | One row per order: `Approved` or `Declined` |
| `inventorydb` | `products` | SKU, name, and `on_hand` |

## Queues

RabbitMQ management UI: [http://localhost:15672](http://localhost:15672) (`guest` / `guest`).

| Queue | Who consumes it |
| --- | --- |
| `payment` | Payment service, message `OrderPlaced` |
| `inventory` | Inventory service, message `OrderPlaced` |
| `order-service` | Order service, the payment and stock results |

## Prerequisites

- .NET SDK 10
- Docker with Compose v2

Messaging uses MassTransit 8.5 on RabbitMQ.

## Run

From this directory:

```bash
docker compose up --build
```

You do not also run `dotnet run`. The containers are the apps.

| What | URL |
| --- | --- |
| Swagger, place an order | http://localhost:8080/swagger |
| Payment rows | http://localhost:8081/api/payments |
| Stock | http://localhost:8082/api/stock |
| RabbitMQ | http://localhost:15672 |
| Jaeger traces | http://localhost:16686 |

PostgreSQL is `localhost`, user `demo`, password `demo`. Databases are `orderdb`, `paymentdb`, and `inventorydb`. Port `5432` is the normal host port. Port `5433` is the same server, for machines that already have PostgreSQL on `5432`.

### Place an order

`POST http://localhost:8080/api/orders`

```json
{
  "customerName": "Ada Lovelace",
  "sku": "WIDGET-1",
  "quantity": 1,
  "scenario": "Success"
}
```

`scenario` chooses the outcome:

| Scenario | Payment | Stock | Order status |
| --- | --- | --- | --- |
| `Success` | Approved | Reserved, stock decreases | `Completed` |
| `PaymentDeclined` | Declined | Still reserved | `Failed` |
| `InsufficientStock` | Approved | Rejected, stock unchanged | `Failed` |

Catalog:

| SKU | Name | Price | Starting stock |
| --- | --- | --- | --- |
| `WIDGET-1` | Blue Widget | 19.99 | 10000 |
| `GADGET-2` | Green Gadget | 49.50 | 10000 |
| `CRATE-3` | Limited Crate | 120.00 | 5 |

Ordering 6 of `CRATE-3` with `Success` fails the stock check for real, because only 5 are on hand.

Run all three scenarios:

```powershell
./scripts/demo.ps1
```

## Run the apps on the host

Start only the infrastructure, then run each project in its own terminal:

```bash
docker compose up postgres rabbitmq jaeger
```

```bash
dotnet run --project src/OrderService
dotnet run --project src/PaymentService
dotnet run --project src/InventoryService
```

Stop the Docker copies of those three services first. They already listen on 8080, 8081, and 8082.

## Tests

```bash
dotnet test
```

## Layout

```
src/EventDrivenDemo.Contracts        messages and the product list
src/OrderService                     API, orders table, result consumer
src/PaymentService                   payment consumer
src/InventoryService                 stock consumer
```
