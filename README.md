# Freelance Marketplace

A database-backed, layered console application built with C# (.NET 10) and Microsoft SQL Server for connecting Clients and Freelancers—supporting SHA-256 authentication, job posting with required skills, skill-matched proposal ranking, atomic contract settlement with tiered commissions, mutual post-completion reviews, and real-time Admin analytics.

## 1. Overview & Key Functionalities

Managing freelance engagements manually often leads to mismatched talent, duplicate bids, payment discrepancies, and a lack of marketplace visibility. Built for **Clients**, **Freelancers**, and **Admins**, this application provides:

- **FR1 — Registration & Authentication:** Register Clients (with initial wallet deposit) and Freelancers (with hourly rate), authenticate securely using SHA-256 hashed passwords (`PasswordHasher`), manage profiles, top up client wallets, and read unread notifications.
- **FR2 — Job Posting & Skill Management:** Clients post open jobs specifying budgets and required skills; Freelancers maintain their skill profiles and proficiency levels (1–5) and browse open jobs.
- **FR3 — Proposal Bidding & Skill-Match Ranking:** Freelancers submit one proposal per job; Clients view proposals automatically ranked by skill-match percentage and accept a single winning proposal (auto-rejecting all competing bids).
- **FR4 — Contracts, Tiered Commission & Atomic Settlement:** Accepting a proposal creates an active contract. Completing and paying a contract atomically deducts the Client's wallet, calculates the Freelancer's tiered commission rate (15% / 10% / 5%), credits the Freelancer's wallet and lifetime earnings, and dispatches a payment notification inside a single SQL transaction.
- **FR5 — Post-Completion Reviews:** Clients submit a single rating (1–5) and comment per contract strictly after the contract has been completed.
- **Reports (R1–R3) & Admin Management:**
  - **R1:** Top Freelancers ranked by lifetime earnings and average review rating.
  - **R2:** Overall Job Fill Rate (filled/completed vs. total posted jobs).
  - **R3:** Skill Demand vs. Supply gap analysis.
  - **Platform Ledger & Controls:** View gross volume, platform fees earned, and net payouts; list all Clients, Freelancers, and Jobs; add master skills; and cancel open jobs.

## 2. Technology Stack & Project Structure

| Component | Technology |
| --- | --- |
| Language & Runtime | C# / .NET 10 |
| Database | Microsoft SQL Server (T-SQL) |
| Data Access | ADO.NET (`Microsoft.Data.SqlClient`) with parameterized queries |
| Unit Testing | NUnit |
| Code Coverage | Coverlet (`coverlet.collector`) & ReportGenerator |

```text
FreelanceMarketplace.sln
├── database/
│   ├── schema.sql               # 3NF DDL (Tables, PKs, FKs, CHECK & UNIQUE constraints)
│   ├── sample_data.sql          # Seeded Admin, Clients, Freelancers, Skills, Jobs, Proposals
│   └── test_db_setup.sql        # Isolated FreelanceMarketplaceTestDB setup script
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

## 3. Setup Instructions

### Prerequisites
- .NET 10 SDK (or compatible .NET SDK)
- Microsoft SQL Server (LocalDB, Express, or Developer Edition)
- SQL Server Management Studio (SSMS) or `sqlcmd`

### Step 1: Clone the Repository
```bash
git clone https://github.com/Divakar-R2005/Freelance-Marketplace.git
cd Freelance-Marketplace
```

### Step 2: Create the Database & Load Sample Data
1. Open SQL Server Management Studio (SSMS) and connect to your SQL Server instance (`localhost`).
2. Open and execute `database/schema.sql` to create the `FreelanceMarketplaceDB` database, all normalized (3NF) tables (`Users`, `Clients`, `Freelancers`, `Skills`, `FreelancerSkills`, `Jobs`, `JobSkills`, `Proposals`, `Contracts`, `Reviews`, `Notifications`), and PK/FK/CHECK/UNIQUE constraints.
3. Open and execute `database/sample_data.sql` to seed sample Admins, Clients, Freelancers, Skills, Jobs, and Proposals.
4. Open and execute `database/test_db_setup.sql` to provision the isolated `FreelanceMarketplaceTestDB` database used by the NUnit test suite.

### Step 3: Configure Database Connection (`appsettings.json`)
Open `FreelanceMarketplace/appsettings.json` and update the connection strings for your SQL Server instance:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=FreelanceMarketplaceDB;Trusted_Connection=True;TrustServerCertificate=True;",
    "TestConnection": "Server=localhost;Database=FreelanceMarketplaceTestDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

- `Trusted_Connection=True` uses Windows Authentication.
- If using SQL Server Authentication, replace `Trusted_Connection=True` with `User Id=<your_user>;Password=<your_password>;`.

## 4. How to Build & Run the Application

From the solution root directory (`Freelance-Marketplace/`):

```bash
dotnet restore
dotnet build
dotnet run --project FreelanceMarketplace
```

### Console Menu Overview

The application provides a loop-driven, role-based console interface in `MainModule.cs` with input validation, masked password entry, and global exception handling:

| Role / Menu | Available Workflows | Reference |
| --- | --- | --- |
| **Auth Menu** | Login, Register Client, Register Freelancer, Exit (`0`) | FR1 |
| **Client Menu** | Post Job, View My Jobs, Review & Accept Ranked Proposals (Open jobs only), Complete & Pay Active Contracts, Submit Reviews (Completed contracts only), Top Up Wallet, View Notifications | FR1–FR5 |
| **Freelancer Menu** | Manage Skills & Proficiency (1–5), Browse Open Jobs, Submit Proposal, View My Proposals & Contracts, View Reviews & Live Wallet/Notifications | FR1–FR5 |
| **Admin Menu** | Report R1 (Top Freelancers), Report R2 (Job Fill Rate), Report R3 (Skill Demand vs. Supply), Platform Ledger Summary, List Clients/Freelancers/Jobs, Add Master Skill, Cancel Open Job | R1–R3, Admin |

## 5. How to Run Unit Tests & Generate the Coverage Report

The NUnit test project (`FreelanceMarketplace.Tests`) executes **12 test scenarios (`TC01`–`TC12`)** covering 19 test methods against the isolated **`FreelanceMarketplaceTestDB`** database. A `[OneTimeSetUp]` safety check verifies the active database before any test runs, and `[TearDown]` deterministically cleans up all temporary records created during each test.

### Run All NUnit Tests
```bash
dotnet test --configuration Release --logger "console;verbosity=normal"
```

### Generate HTML & Text Code Coverage Reports
1. Install ReportGenerator (one-time setup):
   ```bash
   dotnet tool install -g dotnet-reportgenerator-globaltool
   ```
2. Run tests with Cobertura coverage collection and generate the report:
   ```powershell
   Remove-Item -Recurse -Force FreelanceMarketplace.Tests\TestResults, TestCoverageReport -ErrorAction SilentlyContinue

   dotnet test --configuration Release --collect:"XPlat Code Coverage"

   reportgenerator `
     -reports:"FreelanceMarketplace.Tests\TestResults\**\coverage.cobertura.xml" `
     -targetdir:"TestCoverageReport" `
     -reporttypes:Html -classfilters:"-*MainModule;-*Program"
   ```
3. View the coverage summary by opening the HTML dashboard:
   ```powershell
   Start-Process TestCoverageReport\index.html
   ```

### Test Coverage Summary (`MarketplaceTests.cs`)

| Test Case | Test Methods | Scenarios Covered |
| --- | --- | --- |
| **TC01** | 2 | **BR1:** Single proposal acceptance per job, auto-rejection of competing bids, `ProposalAlreadyAcceptedException` |
| **TC02** | 2 | **BR2:** One proposal per freelancer per job, `DuplicateProposalException` |
| **TC03** | 2 | **BR3:** Single review after contract completion, `DuplicateReviewException`, `InvalidContractStateException` |
| **TC04** | 2 | **BR4:** Tiered commission rates (15% / 10% / 5%), atomic wallet updates, lifetime earnings, notifications |
| **TC05** | 3 | Skill match score calculation, contract cancellation lifecycle, ranked proposal ordering |
| **TC06** | 1 | **Reports R1–R3:** Top freelancers, job fill rate (0–100%), skill demand vs. supply gap |
| **TC07** | 1 | `RecordNotFoundException` for non-existent Jobs, Clients, Freelancers, Proposals, and Contracts |
| **TC08** | 2 | Input validation (`ValidationException`) and `InsufficientFundsException` on contract payout |
| **TC09** | 1 | Auth login/register, SHA-256 verification, duplicate email blocking, wallet top-up, notifications |
| **TC10** | 1 | Admin ledger summary, directory lists, master skill creation, cancelling open jobs |
| **TC11** | 1 | Marketplace read endpoints and cross-client authorization checks (`AuthenticationException`) |
| **TC12** | 1 | Entity default constructors and property setter validation guards across all 9 domain classes |
| **Total** | **19** | **All Functional, Reporting & Business Rule Requirements (FR1–FR5, BR1–BR4, R1–R3)** |

## 6. Business Rules & Core Logic

- **BR1 (Single Proposal Acceptance per Job):** Accepting one proposal transitions it to `Accepted`, automatically marks all competing proposals for that job as `Rejected`, and creates an active contract. Attempting to accept a second proposal on the same job throws `ProposalAlreadyAcceptedException`.
- **BR2 (One Proposal per Freelancer per Job):** A freelancer cannot submit multiple bids on the same job. Duplicate submissions are blocked by service validation and unique database constraints, throwing `DuplicateProposalException`.
- **BR3 (Post-Completion Single Review):** Reviews are permitted only after a contract reaches the `Completed` status, and only once per contract. Premature reviews throw `InvalidContractStateException`; duplicate reviews throw `DuplicateReviewException`.
- **BR4 (Tiered Commission Rates):** Commission deducted at contract settlement depends on the freelancer's `LifetimeEarnings` tier:
  - **Tier 1 (`< $5,000`):** `15%` platform fee
  - **Tier 2 (`$5,000 – $14,999.99`):** `10%` platform fee
  - **Tier 3 (`>= $15,000`):** `5%` platform fee
- **Atomic Settlement Transaction:** Paying a contract executes inside a SQL transaction that updates the Client's wallet, Freelancer's wallet, Freelancer's `LifetimeEarnings`, contract status/payout fields, and inserts a payment record in `Notifications`.
- **Skill-Match Score Formula:**
  $$\text{Skill Match Score} = \left(\frac{\text{Matching Required Skills}}{\text{Total Required Skills}}\right) \times 100$$

## 7. Assumptions

1. **Test Database Isolation:** All automated NUnit tests run exclusively against `FreelanceMarketplaceTestDB` so demo data in `FreelanceMarketplaceDB` is never modified or polluted.
2. **Case-Insensitive Skill Matching:** Skill matching compares freelancer skills and job requirements case-insensitively to compute accurate match percentages.
3. **Password Hashing:** User passwords are stored and verified using SHA-256 hashing (`PasswordHasher`) rather than plaintext.
4. **Authorization Boundaries:** Only the owning Client can view ranked proposals or accept a proposal for their job; attempting cross-client access raises `AuthenticationException`.

## 8. Screenshots

### ER Diagram
![alt text](images/ERDiagram.png)

### Console Menu
### Login Menu
![alt text](images/LoginMenu.png)
### Admin Menu
![alt text](images/AdminMenu.png)
### Client Menu
![alt text](images/ClientMenu.png)
### Freelancer Menu
![alt text](images/FreelancerMenu.png)

### Unit Test & Coverage Report
![alt text](images/coverageReport.png)

### Jira BOARD
![alt text](images/JiraBoard.png)

## 9. AI Assistant Disclosure

An AI coding assistant was used during initial planning, Jira sprint structuring, boilerplate scaffolding, and documentation formatting. All database scripts, entity models, parameterized ADO.NET queries, business rule validations, and NUnit tests were reviewed, executed against SQL Server, and verified for presentation.