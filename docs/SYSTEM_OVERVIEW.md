# System Overview - Quick Reference

## Technology Stack

### Programming Language
- **C# (C Sharp)** - Primary language

### Framework
- **.NET Framework 4.8** - Runtime framework

### UI Framework
- **WPF (Windows Presentation Foundation)** - Desktop application framework
- **XAML** - UI markup language

### Database
- **MySQL** - Relational database
- **MySql.Data** (v9.1.0) - Database connector

### Key Libraries

**Charting & Visualization:**
- **LiveCharts.Wpf** (v0.9.8) - Charts and graphs
- **OxyPlot.Wpf** (v2.2.0) - Additional plotting

**Security:**
- **BCrypt.Net-Next** (v4.0.3) - Password hashing

**QR Code:**
- **ZXing.Net** (v0.16.10) - QR code generation and scanning

**Webcam/Video:**
- **AForge.Video** (v2.2.5) - Webcam integration for QR scanning

**Data Access:**
- **Entity Framework** (v6.4.4) - ORM (Object-Relational Mapping)

## Application Type
- **Desktop Application** (Windows)
- **Single-user or Multi-user** (depends on database setup)

## Architecture
- **3-Tier Architecture:**
  - **Presentation Layer:** WPF/XAML UI
  - **Business Logic Layer:** C# code-behind
  - **Data Layer:** MySQL database

## Key Features
- Inventory Management (Palay & Rice)
- Milling Operations Tracking
- Point of Sale (POS) System
- Sales Analytics & Reporting
- User Role Management
- QR Code Integration

