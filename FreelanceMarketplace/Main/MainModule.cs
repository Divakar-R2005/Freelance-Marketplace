using System.Text;
using FreelanceMarketplace.Dao.Implementations;
using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Service.Implementations;
using FreelanceMarketplace.Service.Interfaces;

namespace FreelanceMarketplace.Main;

public class MainModule
{
    private readonly IAuthService _authService;
    private readonly IMarketplaceService _marketplaceService;
    private readonly IAdminService _adminService;
    private User? _currentUser;

    public MainModule(IAuthService authService, IMarketplaceService marketplaceService, IAdminService adminService)
    {
        _authService = authService;
        _marketplaceService = marketplaceService;
        _adminService = adminService;
    }

    public static void Run(string[] args)
    {
        // Wire up DAO -> Service -> Presentation dependencies
        IUserDao userDao = new UserDaoImpl();
        IJobDao jobDao = new JobDaoImpl();
        IProposalDao proposalDao = new ProposalDaoImpl();
        IContractDao contractDao = new ContractDaoImpl();
        IReviewDao reviewDao = new ReviewDaoImpl();
        IReportDao reportDao = new ReportDaoImpl();

        IAuthService authService = new AuthServiceImpl(userDao);
        IMarketplaceService marketplaceService = new MarketplaceServiceImpl(userDao, jobDao, proposalDao, contractDao, reviewDao);
        IAdminService adminService = new AdminServiceImpl(reportDao, userDao, jobDao);

        MainModule app = new(authService, marketplaceService, adminService);
        app.Start();
    }

    public void Start()
    {
        while (true)
        {
            try
            {
                if (_currentUser == null)
                {
                    if (!ShowAuthMenu())
                        break;
                }
                else if (_currentUser.Role == "Admin")
                {
                    ShowAdminMenu();
                }
                else if (_currentUser.Role == "Client")
                {
                    ShowClientMenu();
                }
                else if (_currentUser.Role == "Freelancer")
                {
                    ShowFreelancerMenu();
                }
            }
            catch (MarketplaceException ex)
            {
                PrintError(ex.Message);
                PauseForEnter();
            }
            catch (ArgumentException ex)
            {
                PrintError(ex.Message);
                PauseForEnter();
            }
            catch (Exception ex)
            {
                PrintError($"Unexpected error: {ex.Message}");
                PauseForEnter();
            }
        }
    }

    // =========================================================================
    // AUTHENTICATION & REGISTRATION MENU
    // =========================================================================
    private bool ShowAuthMenu()
    {
        Console.Clear();
        Console.WriteLine("=======================================================");
        Console.WriteLine("   GIG WORKFORCE & FREELANCE TALENT MARKETPLACE");
        Console.WriteLine("=======================================================");
        Console.WriteLine("1. Login");
        Console.WriteLine("2. Register as Client");
        Console.WriteLine("3. Register as Freelancer");
        Console.WriteLine("0. Exit");
        Console.Write("Select an option: ");

        string? choice = Console.ReadLine()?.Trim();
        if (choice == "0")
        {
            Console.Clear();
            Console.WriteLine("Goodbye!");
            return false;
        }

        Console.Clear();
        switch (choice)
        {
            case "1":
                HandleLogin();
                break;
            case "2":
                HandleRegisterClient();
                break;
            case "3":
                HandleRegisterFreelancer();
                break;
            default:
                PrintError("Invalid option. Please enter 0, 1, 2, or 3.");
                break;
        }

        PauseForEnter();
        return true;
    }

    private void HandleLogin()
    {
        string email = ReadRequiredString("Email: ");
        string password = ReadMaskedPassword("Password: ");

        _currentUser = _authService.Login(email, password);
        PrintSuccess($"Welcome back! Logged in as {_currentUser.Email} [{_currentUser.Role}].");
    }

    private void HandleRegisterClient()
    {
        Console.WriteLine("--- Client Registration ---");
        string fullName = ReadRequiredString("Full Name: ");
        string email = ReadRequiredString("Email: ");
        string password = ReadMaskedPassword("Password (min 6 chars): ");
        Console.Write("Company Name (optional, press Enter to skip): ");
        string? company = Console.ReadLine();
        decimal initialDeposit = ReadDecimal("Initial Wallet Deposit ($): ", allowZero: true);

        int id = _authService.RegisterClient(fullName, email, password, company, initialDeposit);
        PrintSuccess($"Client registered successfully! Your User/Client ID is {id}. Please log in.");
    }

    private void HandleRegisterFreelancer()
    {
        Console.WriteLine("--- Freelancer Registration ---");
        string fullName = ReadRequiredString("Full Name: ");
        string email = ReadRequiredString("Email: ");
        string password = ReadMaskedPassword("Password (min 6 chars): ");
        decimal hourlyRate = ReadDecimal("Hourly Rate ($/hr): ", allowZero: false);

        int id = _authService.RegisterFreelancer(fullName, email, password, hourlyRate);
        PrintSuccess($"Freelancer registered successfully! Your User/Freelancer ID is {id}. Please log in to add your skills.");
    }

    // =========================================================================
    // CLIENT CONSOLE MENU
    // =========================================================================
    private void ShowClientMenu()
    {
        Console.Clear();
        Client client = _authService.GetClientProfile(_currentUser!.UserId);

        Console.WriteLine($"--- CLIENT DASHBOARD: {client.FullName} | Wallet: ${client.WalletBalance:N2} ---");
        Console.WriteLine("1. Post a New Job");
        Console.WriteLine("2. View My Posted Jobs");
        Console.WriteLine("3. View Proposals for a Job (Ranked by Skill Match) & Accept");
        Console.WriteLine("4. View My Contracts & Complete/Pay Contract");
        Console.WriteLine("5. Leave a Review for Completed Contract");
        Console.WriteLine("6. Top-Up Wallet Balance");
        Console.WriteLine("9. Logout");
        Console.Write("Select an option: ");

        string? choice = Console.ReadLine()?.Trim();
        Console.Clear();

        switch (choice)
        {
            case "1":
                HandlePostJob(client.ClientId);
                break;
            case "2":
                HandleViewClientJobs(client.ClientId);
                break;
            case "3":
                HandleReviewAndAcceptProposals(client.ClientId);
                break;
            case "4":
                HandleClientContractsAndPayment(client.ClientId);
                break;
            case "5":
                HandleSubmitReview(client.ClientId);
                break;
            case "6":
                decimal topUp = ReadDecimal("Amount to add to wallet ($): ", allowZero: false);
                _authService.TopUpClientWallet(client.ClientId, topUp);
                PrintSuccess($"Added ${topUp:N2} to your wallet.");
                break;
            case "9":
                _currentUser = null;
                PrintSuccess("Logged out.");
                break;
            default:
                PrintError("Invalid selection.");
                break;
        }

        PauseForEnter();
    }

    private void HandlePostJob(int clientId)
    {
        Console.WriteLine("--- Post a New Job ---");
        string title = ReadRequiredString("Job Title: ");
        string desc = ReadRequiredString("Description: ");
        decimal budget = ReadDecimal("Budget ($): ", allowZero: false);

        List<Skill> skills = _marketplaceService.GetAvailableSkills();
        Console.WriteLine("\nAvailable Skills:");
        foreach (Skill s in skills)
            Console.WriteLine($"  [{s.SkillId}] {s.SkillName}");

        string rawIds = ReadRequiredString("Enter required Skill IDs separated by commas (e.g., 1,2,8): ");
        List<int> skillIds = ParseIdList(rawIds);

        int jobId = _marketplaceService.PostJob(clientId, title, desc, budget, skillIds);
        PrintSuccess($"Job posted successfully with Job ID: {jobId}. It is now visible to all freelancers.");
    }

    private void HandleViewClientJobs(int clientId)
    {
        List<Job> jobs = _marketplaceService.GetClientJobs(clientId);
        if (jobs.Count == 0)
        {
            Console.WriteLine("You have not posted any jobs yet.");
            return;
        }

        Console.WriteLine("--- My Posted Jobs ---");
        foreach (Job j in jobs)
        {
            string skillNames = string.Join(", ", j.RequiredSkills.Select(s => s.SkillName));
            Console.WriteLine($"ID: {j.JobId} | {j.Title} | Budget: ${j.Budget:N2} | Status: {j.Status} | Skills: [{skillNames}]");
        }
    }

    private void HandleReviewAndAcceptProposals(int clientId)
    {
        List<Job> openJobs = _marketplaceService.GetClientJobs(clientId)
            .Where(j => j.Status == "Open")
            .ToList();

        if (openJobs.Count == 0)
        {
            Console.WriteLine("You have no open jobs waiting for proposal review.");
            return;
        }

        Console.WriteLine("--- My Open Jobs ---");
        foreach (Job j in openJobs)
        {
            string skillNames = string.Join(", ", j.RequiredSkills.Select(s => s.SkillName));
            Console.WriteLine($"ID: {j.JobId} | {j.Title} | Budget: ${j.Budget:N2} | Status: {j.Status} | Skills: [{skillNames}]");
        }

        int jobId = ReadInt("\nEnter Job ID to view proposals (or 0 to go back): ");
        if (jobId == 0) return;

        if (!openJobs.Any(j => j.JobId == jobId))
        {
            PrintError($"Job #{jobId} is not an open job of yours.");
            return;
        }

        List<Proposal> proposals = _marketplaceService.GetRankedProposalsForJob(jobId, clientId);
        if (proposals.Count == 0)
        {
            Console.WriteLine("No proposals submitted for this job yet.");
            return;
        }

        Console.WriteLine("\n--- Proposals Ranked by Skill Match Score ---");
        foreach (Proposal p in proposals)
        {
            string skills = p.FreelancerSkills.Count > 0 ? string.Join(", ", p.FreelancerSkills) : "None listed";
            Console.WriteLine(
                $"Proposal #{p.ProposalId} | Freelancer: {p.FreelancerName} (ID: {p.FreelancerId}) | " +
                $"Match: {p.SkillMatchScore}% | Bid: ${p.BidAmount:N2} | Status: {p.Status}");
            Console.WriteLine($"   Freelancer Skills: {skills}");
            if (!string.IsNullOrWhiteSpace(p.CoverLetter))
                Console.WriteLine($"   Cover Letter: {p.CoverLetter}");
        }

        Console.Write("\nEnter Proposal ID to ACCEPT (or 0 to go back): ");
        int propId = ReadInt("");
        if (propId == 0) return;

        int contractId = _marketplaceService.AcceptProposal(propId, clientId);
        PrintSuccess($"Proposal #{propId} accepted! Contract #{contractId} is now Active, and other proposals were rejected.");
    }
    private void HandleClientContractsAndPayment(int clientId)
    {
        List<Contract> contracts = _marketplaceService.GetClientContracts(clientId);
        if (contracts.Count == 0)
        {
            Console.WriteLine("You have no contracts yet.");
            return;
        }

        Console.WriteLine("--- My Contracts ---");
        foreach (Contract c in contracts)
        {
            Console.WriteLine(
                $"Contract #{c.ContractId} | Job: {c.JobTitle} | Freelancer: {c.FreelancerName} | " +
                $"Agreed: ${c.AgreedAmount:N2} | Status: {c.Status} | Paid: {(c.IsPaid ? "Yes" : "No")}");
            if (c.IsPaid)
            {
                Console.WriteLine(
                    $"   Settlement: Fee {c.CommissionRate * 100:0.##}% (${c.CommissionAmount:N2}) | Net Paid to Freelancer: ${c.NetPayout:N2}");
            }
        }

        Console.Write("\nEnter Active Contract ID to Complete & Pay (or 0 to go back): ");
        int contractId = ReadInt("");
        if (contractId == 0) return;

        Contract paid = _marketplaceService.CompleteAndPayContract(contractId, clientId);
        PrintSuccess(
            $"Contract #{paid.ContractId} completed and paid!\n" +
            $"Gross: ${paid.AgreedAmount:N2} | Platform Fee ({paid.CommissionRate * 100:0.##}%): ${paid.CommissionAmount:N2} | " +
            $"Net Credited to {paid.FreelancerName}: ${paid.NetPayout:N2}");
    }

    private void HandleSubmitReview(int clientId)
    {
        List<Contract> unreviewed = [.. _marketplaceService.GetClientContracts(clientId)
            .Where(c => c.Status == "Completed")
            .Where(c => !_marketplaceService
                .GetFreelancerReviews(c.FreelancerId)
                .Any(r => r.ContractId == c.ContractId))];

        if (unreviewed.Count == 0)
        {
            Console.WriteLine("No unreviewed completed contracts available.");
            return;
        }

        Console.WriteLine("--- Completed Contracts Pending Review ---");
        foreach (Contract c in unreviewed)
            Console.WriteLine($"Contract #{c.ContractId} | Job: {c.JobTitle} | Freelancer: {c.FreelancerName}");

        int contractId = ReadInt("\nEnter Contract ID to review (or 0 to go back): ");
        if (contractId == 0) return;

        if (!unreviewed.Any(c => c.ContractId == contractId))
        {
            PrintError($"Contract #{contractId} is not pending your review.");
            return;
        }

        int rating = ReadInt("Rating (1 to 5): ");
        Console.Write("Comment (optional): ");
        string? comment = Console.ReadLine();

        int reviewId = _marketplaceService.SubmitReview(contractId, clientId, rating, comment);
        PrintSuccess($"Review #{reviewId} recorded! Thank you for your feedback.");
    }
    // =========================================================================
    // FREELANCER CONSOLE MENU
    // =========================================================================
    private void ShowFreelancerMenu()
    {
        Console.Clear();
        Freelancer fl = _authService.GetFreelancerProfile(_currentUser!.UserId);
        List<Notification> notifications = _authService.GetUserNotifications(fl.FreelancerId, markAsRead: false);
        int unreadCount = notifications.Count(n => !n.IsRead);
        decimal currentFeePct = _marketplaceService.CalculateCommissionRate(fl.LifetimeEarnings) * 100m;

        Console.WriteLine($"--- FREELANCER DASHBOARD: {fl.FullName} | Wallet: ${fl.WalletBalance:N2} | Lifetime: ${fl.LifetimeEarnings:N2} (Fee Tier: {currentFeePct:0.##}%) ---");
        if (unreadCount > 0)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[!] You have {unreadCount} NEW payment/contract notification(s)! Select option 5 to view.");
            Console.ResetColor();
        }

        Console.WriteLine("1. Manage My Skills");
        Console.WriteLine("2. Browse All Open Jobs");
        Console.WriteLine("3. Submit a Proposal for a Job");
        Console.WriteLine("4. View My Submitted Proposals & Contracts");
        Console.WriteLine($"5. View Wallet & Payment Notifications ({unreadCount} unread)");
        Console.WriteLine("6. View My Client Reviews");
        Console.WriteLine("9. Logout");
        Console.Write("Select an option: ");

        string? choice = Console.ReadLine()?.Trim();
        Console.Clear();

        switch (choice)
        {
            case "1":
                HandleManageFreelancerSkills(fl);
                break;
            case "2":
                HandleBrowseOpenJobs();
                break;
            case "3":
                HandleSubmitProposal(fl.FreelancerId);
                break;
            case "4":
                HandleViewFreelancerActivity(fl.FreelancerId);
                break;
            case "5":
                HandleViewFreelancerNotifications(fl);
                break;
            case "6":
                HandleViewFreelancerReviews(fl.FreelancerId);
                break;
            case "9":
                _currentUser = null;
                PrintSuccess("Logged out.");
                break;
            default:
                PrintError("Invalid selection.");
                break;
        }

        PauseForEnter();
    }

    private void HandleManageFreelancerSkills(Freelancer fl)
    {
        Console.WriteLine("--- Your Current Skills ---");
        if (fl.Skills.Count == 0)
            Console.WriteLine("  None added yet.");
        else
            foreach (Skill s in fl.Skills)
                Console.WriteLine($"  - {s.SkillName} (Proficiency: {s.ProficiencyLevel}/5)");

        List<Skill> allSkills = _marketplaceService.GetAvailableSkills();
        Console.WriteLine("\nMaster Skill Catalog:");
        foreach (Skill s in allSkills)
            Console.WriteLine($"  [{s.SkillId}] {s.SkillName}");

        int skillId = ReadInt("Enter Skill ID to add/update (or 0 to go back): ");
        if (skillId == 0) return;

        int level = ReadInt("Proficiency Level (1 = Beginner to 5 = Expert): ");
        _marketplaceService.AddOrUpdateFreelancerSkill(fl.FreelancerId, skillId, level);
        PrintSuccess("Skill profile updated!");
    }

    private void HandleBrowseOpenJobs()
    {
        List<Job> openJobs = _marketplaceService.BrowseOpenJobs();
        if (openJobs.Count == 0)
        {
            Console.WriteLine("No open jobs available right now.");
            return;
        }

        Console.WriteLine("--- Open Marketplace Jobs ---");
        foreach (Job j in openJobs)
        {
            string skills = string.Join(", ", j.RequiredSkills.Select(s => s.SkillName));
            Console.WriteLine($"Job #{j.JobId} | {j.Title} | Client: {j.ClientName} | Budget: ${j.Budget:N2}");
            Console.WriteLine($"   Required Skills: [{skills}]");
            Console.WriteLine($"   Description: {j.Description}");
        }
    }

    private void HandleSubmitProposal(int freelancerId)
    {
        HandleBrowseOpenJobs();
        int jobId = ReadInt("\nEnter Job ID to apply for (or 0 to go back): ");
        if (jobId == 0) return;

        decimal bid = ReadDecimal("Your Bid Amount ($): ", allowZero: false);
        Console.Write("Cover Letter (optional): ");
        string? cover = Console.ReadLine();

        int proposalId = _marketplaceService.SubmitProposal(jobId, freelancerId, bid, cover);
        PrintSuccess($"Proposal #{proposalId} submitted successfully!");
    }

    private void HandleViewFreelancerActivity(int freelancerId)
    {
        Console.WriteLine("--- My Proposals ---");
        List<Proposal> proposals = _marketplaceService.GetFreelancerProposals(freelancerId);
        if (proposals.Count == 0)
            Console.WriteLine("  No proposals submitted yet.");
        else
            foreach (Proposal p in proposals)
                Console.WriteLine($"  Proposal #{p.ProposalId} | Job #{p.JobId} | Bid: ${p.BidAmount:N2} | Status: {p.Status}");

        Console.WriteLine("\n--- My Contracts ---");
        List<Contract> contracts = _marketplaceService.GetFreelancerContracts(freelancerId);
        if (contracts.Count == 0)
            Console.WriteLine("  No contracts yet.");
        else
            foreach (Contract c in contracts)
            {
                string payoutInfo = c.IsPaid
                    ? $"Paid Net: ${c.NetPayout:N2} (Fee: ${c.CommissionAmount:N2})"
                    : "Pending Payment";
                Console.WriteLine($"  Contract #{c.ContractId} | Job: {c.JobTitle} | Agreed: ${c.AgreedAmount:N2} | Status: {c.Status} | {payoutInfo}");
            }
    }

    private void HandleViewFreelancerNotifications(Freelancer fl)
    {
        // Re-fetch fresh from DB so concurrent payments from another terminal appear immediately
        Freelancer fresh = _authService.GetFreelancerProfile(fl.FreelancerId);
        List<Notification> notes = _authService.GetUserNotifications(fl.FreelancerId, markAsRead: true);

        Console.WriteLine($"--- Wallet Summary ---");
        Console.WriteLine($"Current Wallet Balance: ${fresh.WalletBalance:N2}");
        Console.WriteLine($"Lifetime Earnings:      ${fresh.LifetimeEarnings:N2}");

        Console.WriteLine("\n--- Payment & Contract Notifications ---");
        if (notes.Count == 0)
        {
            Console.WriteLine("  No notifications.");
            return;
        }

        foreach (Notification n in notes)
        {
            string tag = n.IsRead ? "     " : "[NEW]";
            Console.WriteLine($"  {tag} [{n.CreatedAt:yyyy-MM-dd HH:mm}] {n.Message}");
        }
    }

    private void HandleViewFreelancerReviews(int freelancerId)
    {
        List<Review> reviews = _marketplaceService.GetFreelancerReviews(freelancerId);
        if (reviews.Count == 0)
        {
            Console.WriteLine("No reviews received yet.");
            return;
        }

        Console.WriteLine("--- Client Reviews ---");
        foreach (Review r in reviews)
        {
            Console.WriteLine($"  Contract #{r.ContractId} | Rating: {r.Rating}/5 | \"{r.Comment ?? "No comment"}\" ({r.CreatedAt:yyyy-MM-dd})");
        }
    }

    // =========================================================================
    // PLATFORM ADMIN CONSOLE MENU
    // =========================================================================
    private void ShowAdminMenu()
    {
        Console.Clear();
        Console.WriteLine("--- PLATFORM ADMIN CONSOLE ---");
        Console.WriteLine("1. Report R1: Top Freelancers by Earnings & Rating");
        Console.WriteLine("2. Report R2: Job Fill Rate");
        Console.WriteLine("3. Report R3: Skill Demand vs. Skill Supply");
        Console.WriteLine("4. Platform Financial & Commission Ledger");
        Console.WriteLine("5. Add New Skill to Master Catalog");
        Console.WriteLine("6. View All Users (Clients & Freelancers)");
        Console.WriteLine("7. View All Jobs / Cancel Stale Open Job");
        Console.WriteLine("9. Logout");
        Console.Write("Select an option: ");

        string? choice = Console.ReadLine()?.Trim();
        Console.Clear();

        switch (choice)
        {
            case "1":
                Console.WriteLine("--- R1: Top Freelancers by Earnings & Rating ---");
                foreach (TopFreelancerReportRow row in _adminService.GetTopFreelancersReport())
                {
                    Console.WriteLine(
                        $"#{row.FreelancerId} {row.FullName,-16} | Earnings: ${row.LifetimeEarnings,9:N2} | " +
                        $"Rating: {row.AverageRating:0.00}/5 ({row.TotalReviews} reviews) | Completed: {row.CompletedContracts}");
                }
                break;

            case "2":
                JobFillRateReportRow r2 = _adminService.GetJobFillRateReport();
                Console.WriteLine("--- R2: Job Fill Rate ---");
                Console.WriteLine($"Total Jobs Posted : {r2.TotalJobsPosted}");
                Console.WriteLine($"Filled Jobs       : {r2.FilledJobs}");
                Console.WriteLine($"Open Jobs         : {r2.OpenJobs}");
                Console.WriteLine($"Cancelled Jobs    : {r2.CancelledJobs}");
                Console.WriteLine($"Fill Rate         : {r2.FillRatePercentage:0.00}%");
                break;

            case "3":
                Console.WriteLine("--- R3: Skill Demand vs. Supply ---");
                foreach (SkillDemandSupplyRow row in _adminService.GetSkillDemandSupplyReport())
                {
                    Console.WriteLine(
                        $"{row.SkillName,-16} | Demand (Jobs): {row.JobDemandCount,2} | " +
                        $"Supply (Freelancers): {row.FreelancerSupplyCount,2} | Gap: {row.DemandSupplyGap:+#;-#;0}");
                }
                break;

            case "4":
                PlatformLedgerSummary ledger = _adminService.GetPlatformLedgerSummary();
                Console.WriteLine("--- Platform Revenue & Commission Ledger ---");
                Console.WriteLine($"Total Contracts        : {ledger.TotalContracts}");
                Console.WriteLine($"Gross Volume Processed : ${ledger.GrossVolumeProcessed:N2}");
                Console.WriteLine($"Platform Fees Earned   : ${ledger.TotalPlatformRevenue:N2}");
                Console.WriteLine($"Paid to Freelancers    : ${ledger.TotalPaidToFreelancers:N2}");
                break;

            case "5":
                string newSkill = ReadRequiredString("Enter new Skill Name: ");
                int skillId = _adminService.AddMasterSkill(newSkill);
                PrintSuccess($"Skill '{newSkill}' added with Skill ID {skillId}.");
                break;

            case "6":
                Console.WriteLine("--- Registered Clients ---");
                foreach (Client c in _adminService.GetAllClients())
                    Console.WriteLine($"  ID: {c.ClientId} | {c.FullName} ({c.Email}) | Wallet: ${c.WalletBalance:N2}");

                Console.WriteLine("\n--- Registered Freelancers ---");
                foreach (Freelancer f in _adminService.GetAllFreelancers())
                    Console.WriteLine($"  ID: {f.FreelancerId} | {f.FullName} ({f.Email}) | Wallet: ${f.WalletBalance:N2} | Lifetime: ${f.LifetimeEarnings:N2}");
                break;

            case "7":
                Console.WriteLine("--- All Marketplace Jobs ---");
                foreach (Job j in _adminService.GetAllJobs())
                    Console.WriteLine($"  Job #{j.JobId} | {j.Title} | Client: {j.ClientName} | Budget: ${j.Budget:N2} | Status: {j.Status}");

                Console.Write("\nEnter Open Job ID to cancel (or 0 to go back): ");
                int cancelJobId = ReadInt("");
                if (cancelJobId != 0)
                {
                    _adminService.CancelOpenJob(cancelJobId);
                    PrintSuccess($"Job #{cancelJobId} has been cancelled.");
                }
                break;

            case "9":
                _currentUser = null;
                PrintSuccess("Logged out.");
                break;

            default:
                PrintError("Invalid selection.");
                break;
        }

        PauseForEnter();
    }

    // =========================================================================
    // CONSOLE INPUT & FORMATTING HELPERS
    // =========================================================================
    private static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input))
                return input.Trim();
            PrintError("Input cannot be empty.");
        }
    }

    private static int ReadInt(string prompt)
    {
        while (true)
        {
            if (!string.IsNullOrEmpty(prompt))
                Console.Write(prompt);

            if (int.TryParse(Console.ReadLine()?.Trim(), out int value))
                return value;

            PrintError("Please enter a valid integer number.");
        }
    }

    private static decimal ReadDecimal(string prompt, bool allowZero)
    {
        while (true)
        {
            Console.Write(prompt);
            if (decimal.TryParse(Console.ReadLine()?.Trim(), out decimal value))
            {
                if (allowZero && value >= 0m) return value;
                if (!allowZero && value > 0m) return value;
            }
            PrintError(allowZero ? "Enter a valid non-negative amount." : "Enter a valid amount greater than 0.");
        }
    }

    private static List<int> ParseIdList(string raw)
    {
        List<int> ids = new();
        foreach (string part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!int.TryParse(part.Trim(), out int id) || id <= 0)
                throw new ValidationException($"'{part.Trim()}' is not a valid positive Skill ID.");
            ids.Add(id);
        }
        return ids;
    }

    private static string ReadMaskedPassword(string prompt)
    {
        Console.Write(prompt);
        StringBuilder sb = new();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                break;
            }
            if (key.Key == ConsoleKey.Backspace && sb.Length > 0)
            {
                sb.Remove(sb.Length - 1, 1);
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                sb.Append(key.KeyChar);
                Console.Write("*");
            }
        }
        return sb.ToString();
    }

    private static void PrintSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n[SUCCESS] {message}");
        Console.ResetColor();
    }

    private static void PrintError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n[ERROR] {message}");
        Console.ResetColor();
    }

    private static void PauseForEnter()
    {
        Console.Write("\nPress Enter to return to the menu...");
        while (Console.ReadKey(intercept: true).Key != ConsoleKey.Enter)
        {
            // Ignore any key other than Enter
        }
        Console.WriteLine();
    }
}