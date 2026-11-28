# 🗄️ Smart Visitor — Complete Database Setup Guide

This guide provides full instructions for setting up the MySQL database for the **Smart Visitor (FYP 2)** backend. It includes the complete list of all **15 tables**, entity relationships, and 3 different methods to import the database (CLI, MySQL Workbench, or phpMyAdmin).

---

## ⚡ Quick 1-Step Setup (Recommended)

From the project root directory, run:

```bash
mysql -u root -p < setup_database.sql
```

*(Enter your local MySQL password when prompted. This will automatically create the `FYP2` database, build all 15 tables, and insert complete seed test data.)*

---

## 📋 Complete Tables Directory (All 15 Tables)

The database consists of **15 relational tables** designed for scalable micro-operations:

| # | Table Name | Purpose / Responsibility |
|---|---|---|
| 1 | **`User`** | Core credentials, authentication, role (`RESIDENT` or `PROVIDER`), contact info, and alert radius. |
| 2 | **`Address`** | Lat/Long coordinates, street address, city, area, and location type for geofencing and navigation. |
| 3 | **`Service`** | Master catalog of recurring household services (Milk Delivery, Newspaper, Garbage Collection, etc.). |
| 4 | **`ServiceProvider`** | Links a user to their primary trade, service radius (km), and cumulative rating score (1.0 to 5.0). |
| 5 | **`Shift`** | Working shifts, active days of the week, and delivery start/end times for each provider. |
| 6 | **`Product`** | Specific items offered under each service category (e.g. Cow Milk, Buffalo Milk, Dawn, Jang). |
| 7 | **`ProviderPrice`** | Rate card — custom unit prices set by individual providers for each product. |
| 8 | **`ServiceRequest`** | Service agreements initiated by residents with requested time slots and status (`PENDING`, `ACCEPTED`, `REJECTED`). |
| 9 | **`Subscription`** | Active recurring delivery contracts created upon agreement acceptance; tracks plan changes & ledger state. |
| 10 | **`Attendance`** | Daily visit logs, handshake status (`ARRIVED`, `COMPLETED`, `APPROVED`), and single-day volume adjustments. |
| 11 | **`Payment`** | Monthly billing ledger, accumulated dues, cash/online payment status, and provider confirmation. |
| 12 | **`OutOfStation`** | Vacation tracking for residents (pause deliveries or redirect to trusted neighbour) and provider shift cover. |
| 13 | **`Alternate`** | Trusted neighbours (for residents) or backup colleagues (for providers) assigned during leave. |
| 14 | **`Rating`** | Resident star reviews (1.0 - 5.0) and feedback comments submitted upon service completion. |
| 15 | **`Notification`** | Push/in-app notifications for doorstep arrivals, completion confirmations, adjustments, and payments. |

---

## 🔄 Entity Relationships (ERD Overview)

```
[User] (Resident)
   │
   ├── (1:N) ──> [Address] (Geolocation / Lat-Long)
   ├── (1:N) ──> [Alternate] (Trusted Neighbours)
   ├── (1:N) ──> [OutOfStation] (Vacations / Pauses)
   ├── (1:N) ──> [Notification]
   │
   └── (1:N) ──> [ServiceRequest] <── (N:1) ── [ServiceProvider]
                       │                              │
                       └──> Creates [Subscription] <──┘
                                   │
                                   ├── (1:N) ──> [Attendance] (Daily Visits)
                                   ├── (1:N) ──> [Payment] (Monthly Ledger)
                                   └── (1:N) ──> [Rating] (5-Star Reviews)

[Service]
   ├── (1:N) ──> [Product] (Items Catalog)
   │                └── (1:N) ──> [ProviderPrice] <── (N:1) ── [ServiceProvider]
   └── (1:N) ──> [ServiceProvider]
                    └── (1:N) ──> [Shift] (Working Windows)
```

---

## 🛠️ Step-by-Step Import Instructions

### Option 1: MySQL Command Line (macOS / Linux / Windows PowerShell)
```bash
# 1. Login to MySQL
mysql -u root -p

# 2. Or import directly from your terminal:
mysql -u root -p < database/full_database_setup.sql
```

### Option 2: MySQL Workbench
1. Open **MySQL Workbench** and connect to your local MySQL instance.
2. Go to **File** > **Open SQL Script...**
3. Select `setup_database.sql` (or `database/full_database_setup.sql`).
4. Click the ⚡ **Execute (all or selection)** button.
5. In the **Schemas** navigator on the left, right-click and select **Refresh All** — you will see `FYP2` with all 15 tables.

### Option 3: phpMyAdmin (XAMPP / WAMP)
1. Open phpMyAdmin (`http://localhost/phpmyadmin`).
2. Click on the **Import** tab at the top.
3. Click **Choose File** and select `setup_database.sql`.
4. Click **Import** at the bottom.

---

## ⚙️ Connecting the Backend API

Once the database is imported, ensure `appsettings.json` matches your local MySQL username and password:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=FYP2;user=root;password=YOUR_PASSWORD_HERE;"
  }
}
```

Run the backend:
```bash
dotnet run --project fyp2.csproj
```

Test the connection in your browser or terminal:
```bash
curl http://localhost:5298/api/test
# Expected output: {"message":"API is working!","status":"OK"}
```
