# Smart Visitor Backend API (FYP 2)

A robust, modular **ASP.NET Core Web API** built with **.NET 9**, **Dapper**, and **MySQL** for the Smart Visitor / Household Delivery Management System.

This backend powers both the iOS SwiftUI mobile application and the React web dashboard, handling service provider matching, doorstep arrival & completion handshakes, recurring subscriptions, attendance tracking, out-of-station delegation, and payment ledgers.

---

## 🚀 Features

- **Authentication & Roles:** Role-based access for Residents and Service Providers (Milk Delivery, Newspaper, Garbage Collection).
- **Daily Delivery Lifecycle & Handshake:**
  - Proximity alerting & doorstep arrival marking (`ARRIVED`)
  - Resident arrival approval (`ARRIVAL_APPROVED`)
  - Provider service completion (`COMPLETED`)
  - Resident confirmation & 5-star rating (`APPROVED` via `/api/serviceprovider/rate`)
- **Interactive Calendar & Day Adjustments:**
  - Monthly attendance heatmaps
  - Single-day volume change or pause requests with provider counter-offer negotiation
  - Recurring subscription plan changes
- **Billing & Payments:**
  - Automatic calculation of unpaid completed visits and ledger balances
  - Two-way payment flow: Provider requests payment, resident pays, provider confirms cash/online receipt
- **Out of Station & Delegation:**
  - Resident vacation mode (pause or redirect to trusted neighbour)
  - Provider coverage delegation to peer colleagues

---

## 🛠️ Tech Stack & Requirements

- **Framework:** .NET 9.0 (ASP.NET Core Web API)
- **Database:** MySQL 8.0+ or MariaDB
- **Data Access:** Dapper (Micro-ORM) + Native MySQL Connector (`MySqlConnector`)
- **Architecture:** Controller-Repository Pattern with modular partial classes

---

## 📦 Getting Started

### 1. Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [MySQL Community Server](https://dev.mysql.com/downloads/mysql/) (or MariaDB)

Verify installation:
```bash
dotnet --version
mysql --version
```

---

## 📦 Database Setup (All 15 Tables)

The system includes a 1-step database script creating the complete schema with **all 15 tables** and seed data.

👉 **See [DATABASE_SETUP_GUIDE.md](DATABASE_SETUP_GUIDE.md) for full ERD relationships and Workbench/phpMyAdmin visual guides.**

### 1-Click Database Setup:
```bash
mysql -u root -p < setup_database.sql
```
*(Creates the `FYP2` database, builds all 15 tables, and inserts initial seed data).*

### Complete 15 Tables Included:
1. `User` — Authentication, residents & service providers
2. `Address` — Geolocation coordinates & geofencing
3. `Service` — Categories (Milk, Newspaper, Garbage, etc.)
4. `ServiceProvider` — Trade profiles, service radius, and ratings
5. `Shift` — Provider working delivery windows
6. `Product` — Catalog items per service
7. `ProviderPrice` — Provider custom unit prices (rate card)
8. `ServiceRequest` — Agreement requests between resident and provider
9. `Subscription` — Active daily delivery agreements & plan change state
10. `Attendance` — Daily visits, doorstep handshake & volume adjustments
11. `Payment` — Monthly billing ledger & cash/online settlement
12. `OutOfStation` — Vacation pause and alternate neighbour delegation
13. `Alternate` — Trusted neighbours & backup colleague contacts
14. `Rating` — Resident 5-star feedback and reviews
15. `Notification` — Doorstep arrivals, completions & payment alerts

---

## ⚙️ Build and Run Backend

Restore dependencies and start the backend server:

```bash
# Restore NuGet packages
dotnet restore

# Build project
dotnet build fyp2.csproj

# Run server on port 5298
dotnet run --project fyp2.csproj --urls "http://0.0.0.0:5298"
```

Once running, verify the API is alive:
```bash
curl http://localhost:5298/api/test
# Returns: {"message":"API is working!","status":"OK"}
```

---

## 🔑 Demo Seed Accounts

| Role | Email | Password | Details |
| :--- | :--- | :--- | :--- |
| **Resident** | `ali@gmail.com` | `12345678` | Resident with active milk delivery subscription |
| **Resident** | `anum@example.test` | `12345678` | Resident with recurring MWF schedule |
| **Provider** | `hamza@example.test` | `12345678` | Milk Provider servicing Sector B / Chakwal |
| **Provider** | `moiz@gmail.com` | `12345678` | Service Provider with assigned daily stops |

---

## 📡 API Endpoints Summary

### Authentication & Users
- `POST /api/auth/login` — Sign in (returns user details and role)
- `POST /api/auth/register` — Register resident or service provider with address & service radius
- `GET /api/user/{id}` — Get profile details
- `PUT /api/user/{id}` — Update profile & location coordinates

### Service Providers & Discovery
- `GET /api/service` — Get list of available services
- `GET /api/serviceprovider` — Get all service providers
- `GET /api/serviceprovider/nearby/{userId}?serviceId=X` — Haversine-based nearby provider discovery
- `POST /api/serviceprovider/rate` — Submit 1-5 star provider review and rating

### Subscriptions & Requests
- `POST /api/servicerequest/create` — Resident requests a new service agreement
- `GET /api/servicerequest/resident/{id}` — View pending resident requests
- `GET /api/servicerequest/provider/{id}` — View incoming provider requests
- `POST /api/servicerequest/{id}/accept` — Provider accepts request (creates subscription)
- `POST /api/servicerequest/{id}/reject` — Provider declines request
- `GET /api/subscription/resident/{id}` — Get active resident subscriptions
- `GET /api/subscription/provider/{id}` — Get provider stops and assigned clients
- `POST /api/subscription/{id}/plan-change` — Request recurring volume/price adjustment
- `POST /api/subscription/{id}/respond-plan-change` — Accept, decline, or counter plan change

### Daily Attendance & Handshake
- `POST /api/attendance/visit` — Mark stop arrival or completion (`ARRIVED`, `COMPLETED`, `APPROVED`)
- `POST /api/attendance/adjust-day` — Single-day modification request (pause delivery or adjust volume)
- `POST /api/attendance/respond-adjustment` — Accept, decline, or counter resident adjustment
- `GET /api/attendance/subscription/{id}?month=X&year=Y` — Get monthly attendance logs
- `GET /api/attendance/resident-schedule/{residentId}?date=YYYY-MM-DD` — Daily schedule for resident
- `GET /api/attendance/provider-jobs/{providerId}?date=YYYY-MM-DD` — Today's delivery jobs for provider

### Payments & Ledger
- `GET /api/payment/unpaid-summary/{subId}` — Live ledger summary (unpaid completed days and balance)
- `POST /api/payment/request-payment` — Provider requests payment collection
- `POST /api/payment/resident-pay` — Resident submits payment confirmation
- `POST /api/payment/provider-confirm` — Provider confirms (`CONFIRM`) or declines (`DECLINE`) receipt

### Out of Station & Neighbours
- `GET /api/outofstation/user/{id}` — Get active vacation / OOS periods
- `POST /api/outofstation` — Set vacation mode with pause or alternate neighbour redirection
- `PUT /api/outofstation/{id}/cancel` — Resume normal daily services
- `GET /api/alternate/user/{id}` — Get trusted neighbours list
- `POST /api/alternate` — Add trusted neighbour

---

## 👥 Sharing with Group Members

Group members can clone this repository, run MySQL `demo/setup.sql`, and launch the backend locally without touching frontend dependencies.

```bash
git clone https://github.com/Jahanzaib-dotcom/fyp2-backend.git
cd fyp2-backend
mysql -u root -p < demo/setup.sql
dotnet run --project fyp2.csproj
```
