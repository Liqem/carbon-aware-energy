# 0001. Use SQL Server (Azure SQL) rather than a NoSQL store

Date: 2026-12-03. Status: accepted.

## Context

The app stores a forecast snapshot for every region every half hour, then asks questions such as "what was forecast 24 hours ahead for this period, and what happened?". That is relational, time-series style data with fixed columns, and the accuracy page needs joins and grouped aggregates.

## Decision

Use SQL Server with Entity Framework Core. Locally this runs on SQL Server LocalDB. In production it runs on the Azure SQL free offer.

## Alternatives considered

- **Document store (for example Cosmos DB):** flexible schema is not needed, joins and aggregates are awkward, and cost is harder to cap.
- **SQLite:** simplest to set up, but behaves differently from Azure SQL, so tests would not prove the production behaviour.
- **PostgreSQL:** a good fit technically, but the target roles and Azure tooling lean towards SQL Server.

## Consequences

- Tests run against the same engine as production.
- A relational schema with foreign keys and indexes keeps the accuracy queries simple.
- Migrations are managed by EF Core and committed to the repo.
