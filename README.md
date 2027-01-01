# LedgerPay

A Pix-style payment back end built around a ledger. Balances are never stored: they are calculated from debit and credit entries.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white)
![Apache Kafka](https://img.shields.io/badge/Apache_Kafka-231F20?logo=apachekafka&logoColor=white)

[Features](#features) · [Architecture](#architecture) · [Getting started](#getting-started) · [API](#api) · [Design decisions](#design-decisions) · [Roadmap](#roadmap)

## Features

- Accounts identified by CPF (the Brazilian taxpayer number), masked in responses
- Deposits and account-to-account transfers
- Safe retries through idempotency keys
- Protection against concurrent spending of the same balance
- Transfer events published to Kafka through a transactional outbox

## Architecture

```mermaid
flowchart LR
    Client -->|HTTP| API
    API -->|one transaction| DB[(PostgreSQL<br/>ledger + outbox)]
    DB -->|every 5 s| Publisher[Outbox publisher]
    Publisher -->|topic: transfer| Kafka
```

The publisher runs inside the API as a background service. Nothing consumes the events yet.

| Project | Responsibility |
|---|---|
| `LedgerPay.Domain` | Entities and business rules |
| `LedgerPay.Application` | Use cases, DTOs and repository interfaces |
| `LedgerPay.Infrastructure` | EF Core, migrations, repositories and the outbox publisher |
| `LedgerPay.Api` | Controllers, error handling and Swagger |
| `LedgerPay.Tests` | Unit and integration tests (xUnit) |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- PostgreSQL
- [Docker](https://www.docker.com/products/docker-desktop/) with Docker Compose

### Run

```shell
# 1. Restore tools and build
dotnet tool restore
dotnet build

# 2. Keep the connection string out of the repository
dotnet user-secrets set "ConnectionStrings:LedgerPay" "Host=localhost;Database=ledgerpay;Username=postgres;Password=<your password>" --project src/LedgerPay.Api

# 3. Create the database
dotnet ef database update --project src/LedgerPay.Infrastructure --startup-project src/LedgerPay.Api

# 4. Start Kafka and Kafka UI
docker compose up -d

# 5. Start the API
dotnet run --project src/LedgerPay.Api
```

| Service | Address |
|---|---|
| Swagger UI | <http://localhost:5080/swagger> |
| Kafka UI | <http://localhost:8080> |
| Kafka broker | `localhost:9092` |

Use `docker compose stop` to turn Kafka off. `docker compose down` also removes its messages.

### Tests

```shell
dotnet test
```

Integration tests are skipped unless `LEDGERPAY_TEST_CONNECTION` points to a PostgreSQL server. The user must be allowed to create databases: each run creates its own and drops it at the end.

```powershell
$env:LEDGERPAY_TEST_CONNECTION = "Host=localhost;Username=postgres;Password=<your password>"
dotnet test
```

## API

| Method | Route | Description | Errors |
|---|---|---|---|
| `POST` | `/accounts` | Create an account | `400` `409` |
| `GET` | `/accounts/{id}` | Get an account | `404` |
| `GET` | `/accounts/{id}/balance` | Get the current balance | `404` |
| `POST` | `/deposits` | Add money to an account | `400` `404` `409` |
| `POST` | `/transfer` | Move money between accounts | `400` `404` `409` `422` |

Errors follow the [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) format. Deposits and transfers require an `Idempotency-Key` header.

**Create an account**

```http
POST /accounts
Content-Type: application/json

{ "holderName": "Ada Lovelace", "document": "529.982.247-25" }
```

**Deposit** (up to 1,000,000.00)

```http
POST /deposits
Idempotency-Key: 7f9c2a1e
Content-Type: application/json

{ "accountId": "<account id>", "amount": 100.00 }
```

**Transfer**

```http
POST /transfer
Idempotency-Key: 3b1d8e40
Content-Type: application/json

{ "fromAccountId": "<account id>", "toAccountId": "<account id>", "amount": 40.30 }
```

## Events

Each completed transfer produces one event on the `transfer` topic, keyed by the source account id:

```json
{
  "TransferId": "<transfer id>",
  "FromAccountId": "<account id>",
  "ToAccountId": "<account id>",
  "Amount": 40.30
}
```

![Transfer events in Kafka UI](docs/kafka-ui.jpg)

## Design decisions

### Ledger

- **Balance is calculated, not stored.** It cannot drift from its history. The cost is a sum on every read, which may call for snapshots later.
- **Amounts are always positive.** The entry type says debit or credit. Both the domain and a database constraint enforce it.
- **Money is exact.** `decimal` in C# and `numeric(18,2)` in PostgreSQL.
- **Entries are traceable.** Both sides of a transfer carry its `TransferId`. A deposit is a single credit, since the money comes from outside the ledger.

### Consistency

- **Row locks on money changes.** `FOR NO KEY UPDATE` stops two requests from spending the same balance.
- **Uniqueness lives in the database.** Unique indexes cover documents and idempotency keys, so simultaneous requests cannot slip through. Reusing a key with different data returns `409`.

### Messaging

- **Transactional outbox.** The event is saved with the money, so it is never lost or sent for a rolled-back transfer. Transfers keep working while Kafka is down.
- **At-least-once delivery.** An event is marked as processed only after Kafka acknowledges it, so consumers must tolerate duplicates.
- **Ordering per account.** The key sends events from one account to the same partition.
- **Single publisher.** Running several API instances would publish duplicates.

### Code

- **No generic repository or mediator.** Repository interfaces are enough to keep EF Core out of the application layer.
- **Tests use a real PostgreSQL.** An in-memory database would hide constraint and SQL translation problems.

## Roadmap

- [x] Accounts, ledger entries and balances
- [x] Deposits and transfers
- [x] Idempotency and concurrency control
- [x] Transactional outbox and Kafka publisher
- [ ] Notifications and rule-based fraud checks
- [ ] API in Docker Compose and Testcontainers
- [ ] OpenTelemetry, load tests and CI with GitHub Actions
- [ ] AWS deployment with Terraform

> [!WARNING]
> There is no authentication yet. Do not expose this API publicly.
