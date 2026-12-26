# Stockroom

A small inventory and order system: products, customers, orders and a dashboard.

![Dashboard](docs/dashboard.png)

**Built with:** ASP.NET Core Web API (.NET 10), PostgreSQL, Entity Framework Core, plain HTML/CSS/JavaScript, xUnit, Docker Compose.

## Run it

You need Docker.

```bash
git clone https://github.com/Andrey06123/Study-Planner.git
cd Study-Planner
docker compose up --build
```

- App: http://localhost:5080
- Swagger: http://localhost:5080/swagger

The database is created and filled with sample data on the first start. To start again from scratch, run `docker compose down -v`.

### Without Docker for the API

You need the .NET 10 SDK. PostgreSQL still runs in Docker.

```bash
docker compose up -d db
dotnet run --project src/InventoryApp.Api --launch-profile http
```

Then open http://localhost:5213.

## Tests

```bash
docker compose up -d db
dotnet test
```

The tests use a real PostgreSQL server because they check transactions and row versions. Each run creates its own temporary database and drops it at the end.

## Order rules

- An order is rejected if any product is short, and the error names the product.
- The price is copied into the order line, so later price changes do not affect old orders.
- Status goes Pending → Paid → Shipped. Pending and Paid orders can be cancelled, which puts the stock back.
- Revenue counts Paid and Shipped orders. "Today" and "this month" are in UTC.

## Concurrency

Two people can order the last item at the same moment. Both requests read "1 in stock", so checking the stock in code is not enough.

`Product` has a row version mapped to PostgreSQL's `xmin` system column, which changes on every update. EF Core adds it to the update:

```sql
UPDATE "Products" SET "StockQuantity" = 0 WHERE "Id" = 1 AND xmin = 742;
```

The first request changes the row. The second one finds no row with the old version, so EF Core throws `DbUpdateConcurrencyException` and the API returns `409 Conflict` with a message asking to try again.

The order and the stock change are saved by one `SaveChanges` call, which is one transaction, so the failed order leaves nothing behind. A check constraint also stops stock from going below zero.

Orders have a row version too, so an order cannot be shipped and cancelled at the same time.

## Structure

```
src/InventoryApp.Api
  Controllers   HTTP endpoints
  Services      business logic, orders are in OrderService
  Dtos          request and response models
  Models        database entities
  Data          DbContext, migrations, sample data
  Errors        exceptions and the global error handler
  wwwroot       frontend
tests/InventoryApp.Tests
```
