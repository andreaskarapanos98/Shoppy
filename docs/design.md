# Shoppy: design

Shoppy is a small online shop built with microservices. A customer places an
order, and several independent services work together to process it.

**Why it exists:** to learn microservices, Docker, Kubernetes, RabbitMQ and CI/CD
by building something real, and to have a project to present in interviews.

## Goals

- Every part can be explained by the person who built it.
- The code stays simple and readable.
- The system keeps accepting orders when the Inventory Service is down, and
  finishes them when it comes back.

## Not included

- Real payments or real emails. Both are simulated.
- Login and user accounts. These may be added at the end.
- A polished shop design. The frontend stays simple.

## Technology

| Part | Choice |
|---|---|
| Services | ASP.NET Core Web API on .NET 10 |
| Databases | PostgreSQL, one database per service |
| Messages | RabbitMQ, using its official .NET client |
| Gateway | YARP |
| Frontend | React |
| Containers | Docker, then Kubernetes (kind) |
| CI/CD | GitHub Actions |

## Services

Each service has one job and its own database. No service may read another
service's database.

| Service | Owns | Main job |
|---|---|---|
| Order | Orders and their status | Accepts orders and tracks their progress |
| Inventory | Products, prices and stock | Reserves and releases stock |
| Payment | Payment attempts | Simulates a payment |
| Notification | Notification log | Simulates sending an email |

## Architecture

```mermaid
flowchart TD
    UI[React frontend] --> GW[API Gateway]
    GW --> O[Order Service]
    GW --> I[Inventory Service]
    GW --> P[Payment Service]
    GW --> N[Notification Service]
    O --- ODB[(Order DB)]
    I --- IDB[(Inventory DB)]
    P --- PDB[(Payment DB)]
    N --- NDB[(Notification DB)]
    O <--> MQ{{RabbitMQ}}
    I <--> MQ
    P <--> MQ
    MQ --> N
```

## Events

An event is a message saying that something has already happened, so its name is
in the past tense.

| Event | Sent by | Received by | Contains |
|---|---|---|---|
| `OrderCreated` | Order | Inventory | Order id, product ids, quantities |
| `InventoryReserved` | Inventory | Order, Payment | Order id, prices, total |
| `InventoryRejected` | Inventory | Order | Order id, reason |
| `PaymentCompleted` | Payment | Order | Order id |
| `PaymentFailed` | Payment | Order, Inventory | Order id, reason |
| `OrderStatusChanged` | Order | Notification | Order id, customer email, new status |

Every event also has a unique event id, so a service can recognise and skip a
message it has already processed.

## When everything works

```mermaid
sequenceDiagram
    actor C as Customer
    participant O as Order
    participant I as Inventory
    participant P as Payment
    participant N as Notification
    C->>O: Place order
    O-->>C: Accepted, status is Pending
    O->>I: OrderCreated
    I->>O: InventoryReserved
    I->>P: InventoryReserved
    P->>O: PaymentCompleted
    O->>N: OrderStatusChanged (Confirmed)
```

All messages between services travel through RabbitMQ. It is left out of this
drawing to keep it readable.

## When something fails

| Problem | What happens |
|---|---|
| Not enough stock | Inventory sends `InventoryRejected`. The order becomes `Rejected`. |
| Payment fails | Payment sends `PaymentFailed`. The order becomes `Cancelled` and Inventory releases the stock. |
| Inventory is down | The message waits in RabbitMQ. The order stays `Pending` until Inventory returns. |
| A message arrives twice | The service sees the known event id and skips it. |
| A message keeps failing | After a few retries it moves to a separate queue for inspection. |

To make failures easy to demonstrate, payments above 1000 always fail.

## Order statuses

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> StockReserved
    Pending --> Rejected
    StockReserved --> Confirmed
    StockReserved --> Cancelled
```

`Confirmed`, `Rejected` and `Cancelled` are final. A late message cannot change them.

## Decisions

**How to build it: two services first.** We start with Order and Inventory
talking over REST, then replace that call with RabbitMQ. Building all four
services over REST first would mean rewriting more code later. Starting directly
with RabbitMQ would hide the problem it solves.

**How services cooperate: each reacts to events.** The alternative is one central
service that tells the others what to do. With four services, reacting to events
is simpler. The cost is that the full flow is not visible in one place, which is
why it is documented here.

**Who sets the price: Inventory.** The frontend sends only product ids and
quantities. Prices from a browser cannot be trusted, and asking Inventory for
prices over REST would stop orders whenever Inventory is down.

**One repository.** All services live together so the project is easy to run and
review. Larger companies often use a repository per service.

## Known limitation

A service saves to its database and then sends an event. If it crashes between
those two steps, the event is lost. The usual solution is called the outbox
pattern. We discuss it in stage 3 and add it only if it is still worth the extra
code.

## Stages

| Stage | Result |
|---|---|
| 0 | Tools, repository and this document |
| 1 | Inventory and Order Services talking over REST |
| 2 | RabbitMQ, Payment and Notification Services |
| 3 | Retries, duplicate messages, failed payments |
| 4 | API Gateway and React frontend |
| 5 | Everything runs with Docker Compose |
| 6 | Automatic tests and image builds |
| 7 | Everything runs on Kubernetes |
| 8 | Monitoring, final README, interview practice |
