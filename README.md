# LedgerPay

A small Pix-style payment back end built with C# and .NET 10 around a ledger: account balances are never stored, they are always calculated from debit and credit entries.

> **Status:** the foundation is in place (accounts, ledger entries and balances). Deposits bring money in and transfers move it between accounts, both protected by idempotency keys.

## Tech stack

- C# / .NET 10 and ASP.NET Core
- Entity Framework Core and PostgreSQL
- Swagger (Swashbuckle)
- xUnit

## API

| Method | Route | Description | Errors |
|---|---|---|---|
| `POST` | `/accounts` | Create an account | `400`, `409` |
| `GET` | `/accounts/{id}` | Get an account | `404` |
| `GET` | `/accounts/{id}/balance` | Get the current balance | `404` |
| `POST` | `/deposits` | Add money to an account (requires an `Idempotency-Key` header) | `400`, `404`, `409` |
| `POST` | `/transfer` | Transfer between accounts (requires an `Idempotency-Key` header) | `400`, `404`, `409`, `422` |

```http
POST /accounts
Content-Type: application/json

{
  "holderName": "Ada Lovelace",
  "document": "529.982.247-25"
}
```

`document` must be a valid CPF (the Brazilian taxpayer number) and can only have one account. Responses mask it: `***.982.247-**`.

```http
POST /deposits
Idempotency-Key: 7f9c2a1e
Content-Type: application/json

{
  "accountId": "<account id>",
  "amount": 100.00
}
```

The first request returns `201` with the deposit and the resulting balance. Repeating it returns `200` with the same body. The limit is 1,000,000.00 per deposit.

Errors use the [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) format.

## Running locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and a PostgreSQL server.

1. Restore the local tools and build the solution:

   ```shell
   dotnet tool restore
   dotnet build
   ```

2. Store your connection string with user secrets, so the password stays out of the repository:

   ```shell
   dotnet user-secrets set "ConnectionStrings:LedgerPay" "Host=localhost;Database=ledgerpay;Username=postgres;Password=<your password>" --project src/LedgerPay.Api
   ```

3. Create the database and apply the migrations:

   ```shell
   dotnet ef database update --project src/LedgerPay.Infrastructure --startup-project src/LedgerPay.Api
   ```

4. Start the API:

   ```shell
   dotnet run --project src/LedgerPay.Api
   ```

Swagger UI is at <http://localhost:5080/swagger>.

## Tests

```shell
dotnet test
```

The integration tests need a PostgreSQL server and are skipped unless `LEDGERPAY_TEST_CONNECTION` is set. The user must be allowed to create databases: each run creates its own and drops it at the end.

```powershell
$env:LEDGERPAY_TEST_CONNECTION = "Host=localhost;Username=postgres;Password=<your password>"
dotnet test
```

## Project structure

```
src/
  LedgerPay.Domain          Entities and Validators (business rules)
  LedgerPay.Application     Services, Repositories (interfaces), DTOs, Mappings and Validators
  LedgerPay.Infrastructure  Data (DbContext), Repositories and Migrations
  LedgerPay.Api             Controllers, error handling and Swagger
tests/
  LedgerPay.Tests           Unit and integration tests
```

## Design decisions

- **The balance is calculated, not stored.** The entries are the only source of truth, so a balance cannot drift away from its history. The cost is a sum on every read, which may call for snapshots once accounts have many entries.
- **Amounts are always positive.** The entry type says whether it is a debit or a credit. The domain checks this, and so does a database constraint.
- **Money is `decimal` in C# and `numeric(18,2)` in PostgreSQL.** Both are exact, unlike floating-point types.
- **A unique index prevents duplicate accounts.** Checking first and inserting later would let two simultaneous requests through.
- **Money changes lock the account row.** Deposits and the sending side of transfers use `FOR NO KEY UPDATE`, so two requests cannot act on the same balance at once.
- **Idempotency keys are unique in the database.** A retry gets the original result, and the same key with different data gets `409`.
- **Both entries of a transfer carry its `TransferId`.** Each movement can be traced back to the operation that caused it.
- **A deposit is a single credit.** The money comes from outside the ledger, so there is no account to debit.
- **Repository interfaces keep EF Core out of the application layer.** There is no generic repository or mediator, because nothing here needs them.
- **Integration tests use a real PostgreSQL.** Constraints and SQL translation are part of the behavior being tested, and an in-memory database would hide problems in both.

## Roadmap

- [x] Accounts, ledger entries and balances
- [x] Deposits and transfers
- [x] Idempotency and concurrency control
- [ ] Docker Compose and Testcontainers
- [ ] Transactional outbox, Kafka, notifications and rule-based fraud checks
- [ ] OpenTelemetry, load tests and CI with GitHub Actions
- [ ] AWS deployment with Terraform

There is no authentication yet, so do not expose this API publicly.
