# Database Scripts

SQL scripts for **Millventory** (MySQL database: `ricemill_db`).

## Seeds (`seeds/`)

Run these to populate sample data (see [RE_SEEDING_INSTRUCTIONS.md](../docs/RE_SEEDING_INSTRUCTIONS.md)):

| Script | Purpose |
|--------|---------|
| `1_seed_variants.sql` | Rice variant prices |
| `2_seed_sales_2025_FIXED_V2.sql` | Recommended sales seed (2025 data) |
| `2a_seed_sales_create.sql` | Sales stored procedure setup |
| `2b_seed_sales_run.sql` / `2c_seed_sales_run.sql` | Sales seed runners |

## Scripts (`scripts/`)

Maintenance, verification, and fix queries (e.g. `clear_all_data.sql`, `verify_*.sql`, `fix_*.sql`).

Run scripts via **MySQL Workbench**, **phpMyAdmin**, or the MySQL command line.
