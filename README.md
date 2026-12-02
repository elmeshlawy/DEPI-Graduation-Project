# SwapIt: Used-Items Sell & Swap Marketplace

> DEPI Graduation Project · ASP.NET Core MVC (.NET 8) · 3-layer architecture
> *SwapIt is a working title.*

SwapIt is a web marketplace where people list used items to **sell** them for a price, **swap** them for any other item (from any category), or allow **both**. The platform coordinates the deal and the shipping through a third-party courier and earns money from fees. It does not own warehouses and does not deliver items itself.

---

## Table of Contents

1. [Features](#features)
2. [Revenue Model](#revenue-model)
3. [Roles & Permissions](#roles--permissions)
4. [Tech Stack](#tech-stack)
5. [Architecture](#architecture)
6. [Business Rules](#business-rules)
7. [Status Lifecycles](#status-lifecycles)
8. [Security](#security)
9. [Getting Started](#getting-started)
10. [Running the Tests](#running-the-tests)
11. [Project Structure](#project-structure)
12. [Scope & Known Limitations](#scope--known-limitations)
13. [Roadmap](#roadmap)
14. [Team](#team)

---

## Features

### For everyone (Guest)
- Home page with featured categories, latest listings and a "How it works" section
- Browse by category, keyword search (case-insensitive), combined filters (type, category, price range, condition, governorate) and sorting (newest, price low to high, price high to low)
- Pagination (12 items per page) with filters kept in the query string
- Listing details: image gallery, owner name and rating, swap preferences, price
- Public seller profiles (name, rating, governorate only)

### For registered users
- Register / login / logout, profile and avatar, change password, forgot password
- Multiple addresses with a default address
- **Listings:** create, edit, deactivate/reactivate, soft delete; 1 to 6 images per listing; Sale, Swap or Both
- **Buying:** Buy Now, checkout with server-side price breakdown, simulated payment method, order tracking, cancel, confirm receipt
- **Selling:** manage incoming orders (confirm / reject / cancel), see net earnings
- **Swapping:** propose a swap with one of your own items, accept / reject / cancel proposals, both parties confirm address and fee, track the swap order
- Favorites, in-app notifications with a bell, ratings and reviews, report a listing or user

### For the Admin
- Dashboard with statistics and charts
- Orders: filters, full details with fulfilment data, status updates through a validated state machine, payment status, courier info, internal notes, cancellation with reason, CSV export
- Manage categories, fee settings (swap fee, sale commission %, shipping fee) and users (block / unblock)
- Listing moderation, moderation of user reports
- Revenue report and a read-only audit log

---

## Revenue Model

| Deal | Who pays what |
|------|---------------|
| **Sale** | The buyer pays *item price + shipping fee*. The seller earns *price − commission*. The buyer never sees the commission. |
| **Swap** | Each party pays a fixed *swap fee* (it includes shipping). If the owner asks for a cash top-up, the proposer pays it and the owner receives it with no extra commission. |

All fees are configured by the Admin. Every order stores a **snapshot** of price, fees and addresses at creation, so later changes never alter old orders. All amounts are calculated **server-side only**.

---

## Roles & Permissions

| Capability | Guest | User | Admin |
|------------|:-----:|:----:|:-----:|
| Browse, search, view listings | ✅ | ✅ | ✅ |
| Register / Login | ✅ | Login only | Login only (seeded) |
| Create / edit / delete listings | ❌ | Own only | Deactivate / remove any |
| Buy items, propose and accept swaps | ❌ | ✅ | ❌ |
| View orders and proposals | ❌ | Own only | All orders |
| Change order status / cancel any order | ❌ | ❌ | ✅ |
| Manage categories, fees, users | ❌ | ❌ | ✅ |
| Dashboard, audit log, reports | ❌ | ❌ | ✅ |

---

## Tech Stack

- **Backend:** C#, ASP.NET Core MVC (.NET 8), ASP.NET Core Identity
- **Data:** SQL Server, Entity Framework Core 8 (Code First + Migrations), LINQ
- **Frontend:** Razor Views, HTML, CSS, JavaScript, Bootstrap 5, Bootstrap Icons, Chart.js
- **Testing:** xUnit (SQLite in-memory for service tests)
- **Concepts:** OOP, N-Tier architecture, Repository + Unit of Work, Result pattern, DTOs and ViewModels

---

## Architecture

```
┌──────────────────────────────────────────────────────────┐
│  SwapIt.PL  (Presentation)                               │
│  Controllers · Areas/Admin · Razor Views · ViewModels    │
│  Middleware · ViewComponents · Identity setup            │
└───────────────────────────┬──────────────────────────────┘
                            │ DTOs (no entities leave the BLL)
┌───────────────────────────▼──────────────────────────────┐
│  SwapIt.BLL  (Business)                                  │
│  Services · Rules (state machine, fee calculator, ...)   │
│  DTOs · Result pattern · Background expiry logic         │
└───────────────────────────┬──────────────────────────────┘
                            │ Repositories / Unit of Work
┌───────────────────────────▼──────────────────────────────┐
│  SwapIt.DAL  (Data)                                      │
│  Models · DbContext · Configurations · Migrations        │
│  Repositories · Unit of Work · Seeder                    │
└──────────────────────────────────────────────────────────┘
```

Key design decisions:

- **Controllers are thin.** They validate input, call a service and map the result. They never touch the `DbContext` or repositories.
- **One place for business rules.** All rules live in the BLL (services and pure rule classes), so every part of the app applies the same logic.
- **One state machine.** Every order status change goes through a single lifecycle service that validates the transition, writes the status history, updates listings and sends notifications.
- **Atomic reservation.** Placing an order or accepting a swap reserves the item(s) in one database transaction, protected by `RowVersion` concurrency tokens, so an item can never be sold or swapped twice.
- **Guid identifiers** for entities. Ownership checks are done in every query for user-owned data (a GUID alone is not authorization).

---

## Business Rules

| ID | Rule |
|----|------|
| BR-01 | Listing types: Sale, Swap or Both. Sale/Both requires a price > 0. Swap/Both can define accepted categories, a wanted description and an optional cash top-up. |
| BR-02 | Every listing is one unique item (quantity 1). No cart, Buy Now only. |
| BR-03 | Listing status: Active, Reserved, Sold, Swapped, Inactive, soft-deleted. Only Active listings can be browsed, bought or proposed on. |
| BR-04 | Placing an order / accepting a swap reserves the item(s) atomically. Cancelling releases them. Completing sets Sold or Swapped. |
| BR-05 | Self-dealing is blocked (no buying or swapping your own item). |
| BR-06 | A swap proposal offers one of your own Active items for a target listing that allows swaps, respecting the owner's accepted categories. |
| BR-07 | Accepting a proposal reserves both items, creates a Swap Order, and auto-closes every other Pending proposal that involves either item. |
| BR-08 | Fees are Admin-configurable. Each order keeps a snapshot. Amounts are calculated on the server only. |
| BR-09 | Sale money flow: buyer pays price + shipping; seller earns price − commission. |
| BR-10 | Swap money flow: each party pays the swap fee; the proposer also pays the cash top-up if set. |
| BR-11 | Order status changes are validated by one state machine, even for the Admin. Completed and Cancelled are final. |
| BR-12 | Every status change is stored with who, when, old and new status and an optional note. |
| BR-13 | Cancellation: before Shipped, either party can cancel. After Shipped, only the Admin can cancel, with a mandatory reason. Everyone involved is notified. |
| BR-14 | Edit/delete a listing only when it is Active and has no open order. Deleting is a soft delete. |
| BR-15 | 1 to 6 images per listing, JPG/PNG/WebP, up to 5 MB each. |
| BR-16 | Blocked users cannot log in, list, buy or swap. Their open orders stay visible to the Admin. |
| BR-17 | Privacy: other users never see your phone or full address, only name, rating and governorate. |

---

## Status Lifecycles

| Entity | Flow |
|--------|------|
| **Listing** | Active → Reserved → Sold / Swapped · Reserved → Active (cancelled) · Active ↔ Inactive · Active / Inactive → Deleted |
| **Sale Order** | Pending → Confirmed → Shipped → Delivered → Completed · Pending / Confirmed → Cancelled · Shipped / Delivered → Cancelled (Admin only, reason required) |
| **Swap Proposal** | Pending → Accepted / Rejected / Cancelled / Closed / Expired |
| **Swap Order** | Awaiting Confirmation → Confirmed (both parties confirmed) → Shipped → Delivered → Completed (both confirmed receipt) · cancellable before Shipped by either party |
| **Payment (simulated)** | Unpaid → Paid → Refunded (when cancelled after payment) |

---

## Security

- Role-based access control: the Admin area is protected by the Admin role, and the BLL re-checks the Admin identity (defense in depth)
- Ownership checks on every query for user-owned data (IDOR prevention). Another user's resource returns `404`
- Global anti-forgery validation on all POST requests; logout is a POST
- ASP.NET Core Identity: password hashing, lockout (5 failed attempts / 10 minutes), unique emails, security-stamp validation so password changes and blocking end other sessions
- Secure cookies (HttpOnly, Secure, SameSite), HTTPS redirection and HSTS
- Security headers including a Content-Security-Policy
- Safe file uploads: extension, size and real file signature (magic bytes) validation, random file names, path-traversal-safe deletion
- Input validation with ViewModels/DTOs (no entity binding, over-posting protection), Razor output encoding (no `Html.Raw` on user content), EF Core parameterized queries
- Open-redirect protection (local `returnUrl` only)
- CSV export with formula-injection protection
- Audit log for status changes, cancellations, fee changes, user blocks and listing removals

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (LocalDB comes with Visual Studio) or SQL Server Express
- Visual Studio 2022 or VS Code
- EF Core CLI tools:

  ```bash
  dotnet tool install --global dotnet-ef
  ```

### 1. Clone

```bash
git clone https://github.com/elmeshlawy/DEPI-Graduation-Project.git
cd DEPI-Graduation-Project
```

### 2. Configure secrets

The connection string defaults to LocalDB in `SwapIt.PL/appsettings.json`. Secrets (admin account) are **never** committed. Store them with .NET user-secrets:

```bash
dotnet user-secrets init --project SwapIt.PL
dotnet user-secrets set "Seed:AdminEmail" "admin@swapit.com" --project SwapIt.PL
dotnet user-secrets set "Seed:AdminPassword" "YourStrongP@ssw0rd" --project SwapIt.PL
```

Optional: use your own SQL Server instance.

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\\SQLEXPRESS;Database=SwapItDb;Trusted_Connection=True;TrustServerCertificate=True" --project SwapIt.PL
```

Optional: seed demo users and listings.

```bash
dotnet user-secrets set "Seed:DemoData" "true" --project SwapIt.PL
```

> The admin password must follow the password policy: at least 8 characters with an upper-case letter, a lower-case letter and a digit.

### 3. Create the database

```bash
dotnet ef database update --project SwapIt.DAL --startup-project SwapIt.PL
```

### 4. Run

```bash
dotnet run --project SwapIt.PL
```

Open the HTTPS address printed in the console. On first start the app creates the roles, the Admin account, the base categories and the default fee settings.

- **Admin area:** `/Admin` (log in with the account you configured in `Seed:AdminEmail`)
- **Users:** register from the site. New accounts always get the User role.

> Configure password recovery using the SMTP settings below.

### Background service

A hosted background service expires Pending swap proposals after 7 days and cancels unconfirmed swap orders after 48 hours. Its interval and thresholds are configured in the `Background` section of `appsettings.json`.

---

## Running the Tests

```bash
dotnet test
```

The tests cover the fee calculator, the order state machine, proposal validation, reservation and release, accepting proposals, ownership (IDOR) checks, listing rules, Admin rules, CSV injection protection and the expiry service.

---

## Project Structure

```
SwapIt.sln
├── SwapIt.DAL/                 Data layer
│   ├── Models/                 Entities and enums
│   ├── Data/                   DbContext, entity configurations, seeder
│   ├── Repositories/           Interfaces and implementations, Unit of Work
│   └── Migrations/
├── SwapIt.BLL/                 Business layer
│   ├── Services/               Interfaces and implementations
│   ├── Rules/                  State machine, fee calculator, validators, CSV writer
│   ├── DTOs/
│   └── Common/                 Result pattern, paging, options
├── SwapIt.PL/                  Presentation layer
│   ├── Controllers/            User-facing controllers
│   ├── Areas/Admin/            Admin controllers and views
│   ├── Views/                  Razor views and shared partials
│   ├── ViewModels/
│   ├── ViewComponents/
│   ├── Middleware/             Security headers, blocked-user check
│   └── wwwroot/                CSS, JavaScript, images, uploads
└── SwapIt.Tests/               xUnit tests
```

---

## Scope & Known Limitations

This is an MVP / prototype. The following are **simulated or out of scope**:

- **Payments are simulated:** a payment method is selected and a payment status is tracked, with no real gateway
- **No real courier integration:** the Admin enters the courier name and tracking number manually
- Marketplace notifications are delivered in-app. Password recovery uses configured SMTP.
- No live chat, no mobile app, no production deployment

The design leaves room to add all of these.

---

## Roadmap

- Real payment gateway
- Courier API integration (automatic tracking updates)
- Email and push notifications
- Counter-offers and bundle swaps
- Live chat between users
- Mobile application
---

## License

This project was built for educational purposes as part of the DEPI graduation project.


### Identity and password recovery

For a new administrator, set `Seed:AdminEmail` and `Seed:AdminPassword` through user secrets (development) or deployment secrets before startup. Existing non-admin accounts are never promoted by the seeder. Demo users require both `Seed:DemoData=true` and `Seed:DemoUserPassword`.

Password recovery uses a TLS-enabled SMTP server. Configure `PasswordResetMail:PublicOrigin` with the site's public HTTPS origin and set `PasswordResetMail:Host` and `PasswordResetMail:From`. Port defaults to 587. Set `PasswordResetMail:Username` and `PasswordResetMail:Password` if required by the relay. Keep credentials in user secrets or deployment secrets. Environment variables use double underscores in place of colons.
