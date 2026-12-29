# Data — "how the business is stored"

Everything that talks to PostgreSQL through EF Core.

* `AppDbContext.cs` — the database session plus the full schema mapping
  (one small private method per table inside `OnModelCreating`).
* `Repositories/` — one file per table group. Each file contains the interface
  (what the services are allowed to ask for) and the EF Core implementation.
* `DataSeeder.cs` — optionally creates development accounts when the user table
  is empty; `DevelopmentDemoSeeder.cs` adds the separate demo dataset.
* `Migrations/` — EF migration history. Review schema changes and use the
  commands in the [API guide](../../../README.md#commands). The
  [Data Protection migration](../Services/Security/README.md#deployment)
  preserves existing keys and deliberately does not drop them on rollback.
