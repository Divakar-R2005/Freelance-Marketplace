# Gig Workforce & Freelance Talent Marketplace

An enterprise-grade, layered **.NET 10** console application backed by **SQL Server (T-SQL)** in **Third Normal Form (3NF)**. It manages the complete freelance lifecycle—role-based authentication, skill-based job matching, proposal bidding, atomic contract settlement with tiered platform commissions, mutual reviews, and administrative analytics—verified by an isolated **NUnit** test suite achieving **89.6% line coverage**.

---

## 1. Architecture & Project Structure

The solution follows a strict, modular **layered architecture** separating presentation, business logic, data access, and domain entities.

```text
FreelanceMarketplace.sln
├── database/
│   ├── 01_schema.sql               # 3NF DDL (Tables, PKs, FKs, CHECK & UNIQUE constraints)
│   ├── 02_sample_data.sql          # Seeded Admin, Clients, Freelancers, Skills, Jobs, Proposals
│   └── 04_test_db_setup.sql        # Isolated FreelanceMarketplaceTestDB setup script
├── FreelanceMarketplace/
│   ├── Entity/                     # Domain models with private backing fields & validation
│   ├── Exceptions/                 # Custom domain exceptions (BR1–BR4, Auth, Not Found)
│   ├── Util/                       # AppConfigReader, DbConnectionFactory, PasswordHasher (SHA-256)
│   ├── Dao/
│   │   ├── Interfaces/             # IUserDao, IJobDao, IProposalDao, IContractDao, IReviewDao, IReportDao
│   │   └── Implementations/        # Parameterized ADO.NET (T-SQL) implementations
│   ├── Service/
│   │   ├── Interfaces/             # IAuthService, IMarketplaceService, IAdminService
│   │   └── Implementations/        # Business rules, transactions, skill matching, reporting
│   ├── Main/
│   │   └── MainModule.cs           # Role-based interactive console menus (Auth, Client, Freelancer, Admin)
│   ├── appsettings.json            # DefaultConnection & TestConnection strings
│   └── Program.cs                  # Application entry point
└── FreelanceMarketplace.Tests/
    └── MarketplaceTests.cs         # NUnit suite (TC01–TC12) running against FreelanceMarketplaceTestDB
```

---

## 2. Database Schema & Business Rules

### Key Tables (3NF)
* **Users** (`UserId`, `FullName`, `Email`, `PasswordHash`, `Role`) — Unified authentication table for `Admin`, `Client`, and `Freelancer`.
* **Clients** & **Freelancers** — Role-specific profiles linked 1:1 to `Users` (holding `WalletBalance`, `CompanyName`, `HourlyRate`, and `LifetimeEarnings`).
* **Skills**, **FreelancerSkills**, **JobSkills** — Master skill catalog with junction tables enabling N:M relationships and proficiency ratings (`1–5`).
* **Jobs**, **Proposals**, **Contracts**, **Reviews** — Core marketplace workflow tables enforcing referential integrity.
* **Notifications** — Persistent payment and contract alerts read across concurrent user sessions.

### Enforced Business Rules (BR1–BR4)
| Rule | Description | Enforcement |
| :--- | :--- | :--- |
| **BR1** | Only **one contract / accepted proposal** per job; accepting one automatically rejects all others. | Service transaction + `ProposalAlreadyAcceptedException` |
| **BR2** | A freelancer can submit only **one proposal per job**. | Unique constraint + `DuplicateProposalException` |
| **BR3** | A client can submit only **one review per contract**, and only after completion. | `InvalidContractStateException` + `DuplicateReviewException` |
| **BR4** | **Tiered platform commission** based on the freelancer's `LifetimeEarnings`. | **15%** (`< $5,000`), **10%** (`$5,000 – $14,999.99`), **5%** (`>= $15,000`) |

---

## 3. Prerequisites & Setup

* **.NET 10 SDK**
* **SQL Server** (LocalDB, Express, or Developer Edition)

### Step 1: Create Both Databases
Run the SQL scripts in **SSMS** or **Azure Data Studio**:
1. Execute `database/01_schema.sql` and `database/02_sample_data.sql` to create **`FreelanceMarketplaceDB`**.
2. Execute the same scripts targeting **`FreelanceMarketplaceTestDB`** so NUnit tests stay completely isolated from production/demo data.

### Step 2: Configure Connection Strings
Verify `FreelanceMarketplace/appsettings.json` matches your SQL Server instance:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=FreelanceMarketplaceDB;Trusted_Connection=True;TrustServerCertificate=True;",
    "TestConnection": "Server=localhost;Database=FreelanceMarketplaceTestDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### Step 3: Build & Run
```bash
dotnet build
dotnet run --project FreelanceMarketplace
```

---

## 4. Design Assumptions & Security Notes

* **Unified Authentication:** All roles authenticate against `Users` using lowercase hex **SHA-256** hashes (`PasswordHasher`). Password inputs in the console are masked with `*`.
* **Atomic Wallets & Settlement:** Contract payment deducts the full agreed amount from the Client's wallet, calculates the BR4 commission fee, credits the net payout to the Freelancer's wallet and `LifetimeEarnings`, and inserts a `Notification` row inside a SQL transaction.
* **Console UX:** Screens clear cleanly before each menu and option output, and pause until **Enter** is pressed (preventing accidental keypresses from wiping results or error messages).
* **Filtered Client Workflows:** Client Option **3** lists only `Open` jobs waiting for proposal review; Option **5** lists only `Completed` contracts that have not yet been reviewed.

---

## 5. Testing & Code Coverage

The NUnit suite runs exclusively against **`FreelanceMarketplaceTestDB`** via `AppConfigReader.SetActiveConnectionName("TestConnection")` in `[OneTimeSetUp]`—with a hard database-name assertion to prevent ever touching `FreelanceMarketplaceDB`—and cleans up created records in `[TearDown]`.

### Coverage Summary
* **Test Cases:** `TC01`–`TC12` (BR1–BR4, lifecycle transitions, skill match scoring, R1–R3 reports, auth/notifications, admin operations, entity validation, not-found & insufficient-funds exceptions).
* **Line Coverage:** **89.6%** (`1,401 / 1,563` coverable lines, excluding `MainModule` and `Program`).

### Run Tests & Generate Coverage Report
```powershell
# Run all tests with detailed output
dotnet test --logger "console;verbosity=detailed"

# Collect Coverlet code coverage
Remove-Item -Recurse -Force FreelanceMarketplace.Tests/TestResults -ErrorAction SilentlyContinue
dotnet test --collect:"XPlat Code Coverage"

# Generate readable HTML report (requires dotnet-reportgenerator-globaltool)
reportgenerator -reports:"FreelanceMarketplace.Tests/TestResults/**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html -classfilters:"-*MainModule;-*Program"
```
Open `coveragereport/index.html` to view the full class-by-class breakdown.

---

## 6. Demo Guide

### Demo A1: Single-Acceptance Rule (BR1) & Duplicate Proposal Block (BR2)
1. Log in as a **Client** (e.g., `david@cloudscale.dev`).
2. Select **3. View Proposals for a Job & Accept** → pick an `Open` job with multiple bids.
3. Accept one proposal → verify it creates an `Active` contract and automatically marks competing proposals as `Rejected`.
4. Confirm that attempting to accept a second proposal for the same job or submit a duplicate bid from the same freelancer is blocked.

### Demo A2: Tiered Commission & Two-Terminal Concurrency
1. Open **two terminals** running `dotnet run --project FreelanceMarketplace`.
2. **Terminal 1 (Client):** Log in as a Client with an `Active` contract (e.g., `carol@retailhub.com`).
3. **Terminal 2 (Freelancer):** Log in as the assigned Freelancer (e.g., `sophia.ui@gmail.com`). Note the starting wallet balance and fee tier.
4. **Terminal 1:** Select **4. View My Contracts & Complete/Pay Contract** and pay the contract. Verify the tiered fee calculation (15% / 10% / 5%) and net payout.
5. **Terminal 2:** Select **5. View Wallet & Payment Notifications** → verify the updated wallet balance, increased `LifetimeEarnings`, and unread payout notification appear immediately from the database.

### Admin Analytics (R1–R3)
Log in as **Admin** (`admin@marketplace.com`) to inspect:
* **R1:** Top Freelancers by Earnings & Rating
* **R2:** Job Fill Rate
* **R3:** Skill Demand vs. Skill Supply
* **Platform Ledger:** Gross Volume, Platform Fees Earned, and Net Payouts