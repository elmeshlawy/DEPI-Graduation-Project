# SwapIt

SwapIt is a DEPI graduation project built with ASP.NET Core MVC and SQL Server. Members can sell a used item, offer it in exchange for another item, or allow both options on the same listing. Each listing represents one physical item. A purchase reserves it immediately, while a swap reserves both items when the owner accepts the proposal.

## Run locally

You need the **.NET 8 SDK** and a running **SQL Server** instance. The following PowerShell example uses Windows authentication and SQL Server Express. Run the commands from the directory containing `SwapIt.sln`.

```powershell
git clone https://github.com/elmeshlawy/DEPI-Graduation-Project.git
cd DEPI-Graduation-Project
dotnet restore SwapIt.sln
```

If you already have the project locally, open its solution directory and start with `dotnet restore SwapIt.sln`. Set the connection for your own SQL Server instance. This example uses a separate development database named `SwapItDev`.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'Server=.\SQLEXPRESS;Database=SwapItDev;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True' --project SwapIt.PL
```

To create a local admin account on a fresh database, choose an email and password. Replace the placeholder before running the second command.

```powershell
dotnet user-secrets set "Seed:AdminEmail" "admin@swapit.test" --project SwapIt.PL
dotnet user-secrets set "Seed:AdminPassword" "<your-local-admin-password>" --project SwapIt.PL
dotnet run --project SwapIt.PL --launch-profile https
```

Open **[https://localhost:7173](https://localhost:7173)**. On startup, the application applies pending EF Core migrations and initializes roles, categories and fee settings. The SQL Server login needs permission to create or update the selected database. Check the startup log if the website opens but the expected data is missing.

For a populated demo, set `Seed:DemoData` to `true` and configure `Seed:DemoUserPassword` with a local password before starting the application. Alternatively, register two ordinary accounts and create your own listings. The project also includes a backup at [Database/SwapItDb.bak](Database/SwapItDb.bak).

## How a transaction works

| Stage | Sale | Swap |
| --- | --- | --- |
| Start | The buyer selects **Buy Now**, chooses an address and pays from their wallet. The order is **Pending**. | The proposer selects one of their own eligible listings. Both items stay available until the owner accepts. |
| Confirm | The seller accepts. Rejection releases the item and refunds the buyer. | Acceptance reserves both items and closes competing proposals. Each party confirms their address and pays their share. The order becomes **Confirmed** after both payments. |
| Ship and deliver | The admin selects a courier, enters tracking and marks the order **Shipped**, then **Delivered**. | The same steps apply. Each participant sees the courier and tracking information on the swap page. |
| Confirm receipt | The buyer confirms receipt. The item becomes **Sold** and the seller receives the net proceeds. | Each participant confirms receipt of their incoming item. The first receipt leaves the order **Delivered**. The second completes the order, marks both items **Swapped** and settles any price difference. |

A **Sale & Swap** listing offers both entry points. The first successful purchase or accepted proposal reserves the item. Admins manage fulfillment. Completion requires the participants’ receipt confirmation, and wallet payment status comes from the transaction ledger.

## Wallets, fees and refunds

New sales and swaps use the wallet for payment. Users can top up or withdraw demo funds with simulated cards. If the balance is insufficient, the transaction page shows the shortfall and supports an inline top-up. The participant still confirms the payment separately.

- **Sale:** The buyer pays the item price plus shipping at checkout. The seller receives the item price minus the saved commission after the buyer confirms receipt.
- **Swap:** Each participant pays the configured swap fee. The owner can offer to pay a price difference or ask to receive one. The agreed payer covers it at confirmation and the recipient receives it after both receipts.
- **Cancellation:** Each wallet receives the amount it actually paid. If only one participant has paid for a swap, only that participant receives a refund.
- **History:** Orders retain the agreed prices, fees and addresses. Wallet entries record debits, credits and refunds. A late receipt acknowledgment on a historical completed order records the participant’s action without issuing another payout.

For example, with a sale price of EGP 1,000, EGP 50 shipping and a 5% commission, the buyer pays **EGP 1,050** and the seller receives **EGP 950**. These are example fee settings.

## Main features

- **Explore and listings:** Search and filter by category, price, condition or governorate. Signed-in users see other owners’ listings in Explore and manage their own inventory in **My Listings**.
- **Swap workspace:** Select an eligible item, review who pays whom, accept an offer, confirm an address, pay and track both receipts from the transaction page.
- **Accounts:** ASP.NET Core Identity handles sign-in and roles. Members manage addresses, favorites, notifications and participant reviews.
- **Admin area:** Manage users, listings, categories and fees. Dispatch orders with Bosta, Aramex or Mylerz, track receipt progress, and review reports and the audit log.

## Project structure

| Project | Responsibility |
| --- | --- |
| [SwapIt.PL](SwapIt.PL/) | ASP.NET Core MVC controllers, Razor views, view models, JavaScript and the admin area. |
| [SwapIt.BLL](SwapIt.BLL/) | Listing, sale, swap and wallet services, fee calculations, authorization checks and order transition rules. |
| [SwapIt.DAL](SwapIt.DAL/) | EF Core entities, SQL Server mappings, repositories, unit of work, migrations and seed data. |
| [SwapIt.Tests](SwapIt.Tests/) | xUnit tests for business rules, transaction behavior, wallet settlements and regressions. |

SQL Server transactions keep payments and reservations together. Row-version checks handle competing updates, and unique indexes prevent duplicate active reservations or duplicate wallet entries for the same wallet, order and transaction type.

## Build and test

```powershell
dotnet build SwapIt.sln
dotnet test SwapIt.Tests/SwapIt.Tests.csproj
dotnet run --project SwapIt.PL --no-build -- --validate-routes-only
```

The **4 December 2026** project verification run reported **104 tests passed, 0 failed and 0 skipped**. Separate browser checks on an isolated SQL Server database completed both paths from a Sale & Swap listing: purchase through buyer receipt, and exchange through the second participant’s receipt and a single wallet payout.

### Try the swap flow

1. Sign in as two ordinary users in separate browser sessions. Give each user an active swap-eligible item.
2. Open the other user’s item, select **Propose Swap** and choose an eligible item. Accept from the owner’s session.
3. Each participant selects an address and clicks **Pay with Wallet & Confirm**. Top up if needed.
4. From the admin order page, select a courier, add a tracking number and click **Save & Mark as Shipped**. Select **Mark as Delivered** when simulating delivery.
5. Confirm receipt from one participant’s session and check that the order stays **Delivered**. Confirm from the other session and check **Completed** and the agreed wallet settlement.

## Team

| Team member | Responsibility |
| --- | --- |
| Mahmoud El-Saeedy | Database design, repositories and migrations |
| Abdelrahman El-Meshalawy | Frontend views, CSS and JavaScript |
| Manar Gamal | Controllers, authentication and middleware |
| Moamen Hamdy | Business logic for listings, sales and user accounts |
| Mohamed Hathout | Business logic for swaps, admin tools and reporting |

## Demo scope

SwapIt runs locally for the graduation project. Card funding and withdrawals use simulated funds. Courier assignment and delivery updates are entered by the admin. The demo requires neither a payment gateway nor a live shipping API.
