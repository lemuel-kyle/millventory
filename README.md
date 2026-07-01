# Millventory

**Rice Mill Inventory Management System** — a desktop application for managing palay buying, rice buying, milling operations, inventory, POS sales, analytics, and user administration.

**Developer:** Lemuel Kyle Raner  
**Copyright © 2025 Lemuel Kyle Raner**

---

## Features

- **Operations** — Palay buying, rice buying, and milling input forms with validation
- **Inventory** — Palay and rice inventory with role-based edit/delete permissions
- **POS** — Point of sale with QR scanning and manual product entry
- **Price List** — Rice variant pricing with bulk QR code & price list printing
- **Analytics** — Dashboard KPIs, sales analytics, and milling recovery reports
- **Admin** — User management, activity logs, and export
- **Security** — BCrypt password hashing, hardcoded RBAC (Admin, Cashier/Sales, Warehouse Manager)

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Language | C# |
| Framework | .NET Framework 4.8 |
| UI | WPF (XAML) |
| Database | MySQL |
| Charts | LiveCharts, OxyPlot |
| QR Codes | ZXing.Net |
| Password Hashing | BCrypt.Net-Next |

---

## Project Structure

```
Millventory/
├── README.md                 # This file
├── inventory_rice_mill.sln   # Visual Studio solution
├── inventory_rice_mill/      # Main WPF application source
│   ├── Pages/                # UI pages (Input, Inventory, POS, Admin, Analytics)
│   ├── Properties/           # Assembly info & resources
│   ├── Images/               # App logo and assets
│   └── Data.cs               # Database connection settings
├── docs/                     # Documentation & guides
├── database/
│   ├── seeds/                # Sample/seed data SQL scripts
│   └── scripts/              # Maintenance, verification & fix scripts
└── packages/                 # NuGet packages (restored via Visual Studio)
```

> **Note:** Open `inventory_rice_mill.sln` in Visual Studio to build and run the project.

---

## Getting Started

### Prerequisites

- Windows 10 or later
- [Visual Studio 2019/2022](https://visualstudio.microsoft.com/) with **.NET desktop development** workload
- [MySQL Server](https://dev.mysql.com/downloads/mysql/) or XAMPP (for development)
- MySQL database named `ricemill_db`

### Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/YOUR_USERNAME/millventory.git
   cd millventory
   ```

2. **Open the solution**  
   Double-click `inventory_rice_mill.sln` in Visual Studio.

3. **Restore NuGet packages**  
   Visual Studio restores packages automatically on build. If needed: **Tools → NuGet Package Manager → Restore NuGet Packages**.

4. **Configure the database**
   - Create a MySQL database named `ricemill_db`
   - Import your schema (tables: `UserList`, `palay`, `rice`, `milling`, `Variants`, etc.)
   - Update the connection string in `inventory_rice_mill/Data.cs` if needed:
     ```csharp
     public static string ConnectionString = "Server=localhost;Database=ricemill_db;User ID=root;Password=YOUR_PASSWORD;";
     ```

5. **Seed sample data (optional)**  
   Run scripts from `database/seeds/` in order (see `docs/RE_SEEDING_INSTRUCTIONS.md`).

6. **Build and run**  
   Press **F5** or **Build → Build Solution**, then run `Millventory.exe` from `inventory_rice_mill/bin/Debug/`.

### Default Roles

| Role | Access |
|------|--------|
| **Admin** | Full access including user management |
| **Cashier/Sales** | POS, price list, sales view |
| **Warehouse Manager** | Palay/rice/milling inputs, inventory view |

Admin users are created in the database only. See `docs/ADMIN_USER_CREATION.md`.

---

## Documentation

Additional guides are in the [`docs/`](docs/) folder:

| Document | Description |
|----------|-------------|
| `SYSTEM_OVERVIEW.md` | Architecture and feature overview |
| `ADMIN_USER_CREATION.md` | How to create admin users in MySQL |
| `DEPLOYMENT_AND_SECURITY.md` | Production deployment and security |
| `RE_SEEDING_INSTRUCTIONS.md` | Database seeding steps |
| `PERMISSION_EXPLANATION.md` | Role-based access control |
| `SALES_FORMULAS.md` / `DASHBOARD_FORMULAS.md` | Analytics formulas |

---

## License

This project was developed by **Lemuel Kyle Raner** as a capstone desktop application.  
All rights reserved unless otherwise specified.

---

## Contact

**Lemuel Kyle Raner** — Developer of Millventory
