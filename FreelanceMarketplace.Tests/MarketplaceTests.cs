using FreelanceMarketplace.Dao.Implementations;
using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Service.Implementations;
using FreelanceMarketplace.Service.Interfaces;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;
using NUnit.Framework;

namespace FreelanceMarketplace.Tests;


[TestFixture]
public class MarketplaceTests
{
    private IAuthService _authService = null!;
    private IMarketplaceService _marketplaceService = null!;
    private IAdminService _adminService = null!;

    // Track IDs created during each test for deterministic cleanup
    private readonly List<int> _createdUserIds = [];
    private readonly List<int> _createdJobIds = [];

    [OneTimeSetUp]
    public void GlobalSetup()
    {
        AppConfigReader.SetActiveConnectionName("TestConnection");

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        if (!conn.Database.Equals("FreelanceMarketplaceTestDB", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Fail($"Safety check failed: Tests attempted to run against '{conn.Database}' instead of 'FreelanceMarketplaceTestDB'.");
        }
    }

    [SetUp]
    public void SetUp()
    {
        IUserDao userDao = new UserDaoImpl();
        IJobDao jobDao = new JobDaoImpl();
        IProposalDao proposalDao = new ProposalDaoImpl();
        IContractDao contractDao = new ContractDaoImpl();
        IReviewDao reviewDao = new ReviewDaoImpl();
        IReportDao reportDao = new ReportDaoImpl();

        _authService = new AuthServiceImpl(userDao);
        _marketplaceService = new MarketplaceServiceImpl(userDao, jobDao, proposalDao, contractDao, reviewDao);
        _adminService = new AdminServiceImpl(reportDao, userDao, jobDao);

        _createdUserIds.Clear();
        _createdJobIds.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        if (_createdJobIds.Count == 0 && _createdUserIds.Count == 0)
            return;

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();

        foreach (int jobId in _createdJobIds)
        {
            ExecuteCleanup(conn, "DELETE FROM Reviews WHERE ContractId IN (SELECT ContractId FROM Contracts WHERE JobId = @Id);", jobId);
            ExecuteCleanup(conn, "DELETE FROM Contracts WHERE JobId = @Id;", jobId);
            ExecuteCleanup(conn, "DELETE FROM Proposals WHERE JobId = @Id;", jobId);
            ExecuteCleanup(conn, "DELETE FROM JobSkills WHERE JobId = @Id;", jobId);
            ExecuteCleanup(conn, "DELETE FROM Jobs WHERE JobId = @Id;", jobId);
        }

        foreach (int userId in _createdUserIds)
        {
            ExecuteCleanup(conn, "DELETE FROM Reviews WHERE ClientId = @Id OR FreelancerId = @Id;", userId);
            ExecuteCleanup(conn, "DELETE FROM Contracts WHERE FreelancerId = @Id;", userId);
            ExecuteCleanup(conn, "DELETE FROM Proposals WHERE FreelancerId = @Id;", userId);
            ExecuteCleanup(conn, "DELETE FROM FreelancerSkills WHERE FreelancerId = @Id;", userId);
            ExecuteCleanup(conn, "DELETE FROM Notifications WHERE UserId = @Id;", userId);
            ExecuteCleanup(conn, "DELETE FROM Users WHERE UserId = @Id;", userId);
        }
    }

    private static void ExecuteCleanup(SqlConnection conn, string sql, int id)
    {
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
    }

    // Helper methods to create isolated test actors & jobs
    private int CreateTestClient(decimal initialDeposit = 10000m)
    {
        string email = $"test.client.{Guid.NewGuid():N}@test.com";
        int id = _authService.RegisterClient("Test Client", email, "Pass@123", "TestCorp", initialDeposit);
        _createdUserIds.Add(id);
        return id;
    }

    private int CreateTestFreelancer(decimal hourlyRate = 60m, decimal startingLifetimeEarnings = 0m)
    {
        string email = $"test.fl.{Guid.NewGuid():N}@test.com";
        int id = _authService.RegisterFreelancer("Test Freelancer", email, "Pass@123", hourlyRate);
        _createdUserIds.Add(id);

        if (startingLifetimeEarnings > 0m)
        {
            using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
            using SqlCommand cmd = new("UPDATE Freelancers SET LifetimeEarnings = @Earn WHERE FreelancerId = @Id;", conn);
            cmd.Parameters.AddWithValue("@Earn", startingLifetimeEarnings);
            cmd.Parameters.AddWithValue("@Id", id);
            conn.Open();
            cmd.ExecuteNonQuery();
        }

        return id;
    }

    private int CreateTestJob(int clientId, decimal budget = 2000m, List<int>? skillIds = null)
    {
        int jobId = _marketplaceService.PostJob(
            clientId,
            "Test Capstone Job",
            "Integration test job description.",
            budget,
            skillIds ?? [1, 2]);
        _createdJobIds.Add(jobId);
        return jobId;
    }

    // =========================================================================
    // TC01: Business Rule BR1 (Only one proposal accepted per job; others rejected)
    // =========================================================================
    [Test]
    public void TC01_AcceptProposal_AllowsSingleAcceptance_AndRejectsOthers()
    {
        int clientId = CreateTestClient();
        int fl1 = CreateTestFreelancer();
        int fl2 = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId);

        int prop1 = _marketplaceService.SubmitProposal(jobId, fl1, 1800m, "First bid");
        int prop2 = _marketplaceService.SubmitProposal(jobId, fl2, 1900m, "Second bid");

        int contractId = _marketplaceService.AcceptProposal(prop1, clientId);

        Assert.That(contractId, Is.GreaterThan(0));
        List<Proposal> proposals = _marketplaceService.GetRankedProposalsForJob(jobId, clientId);
        Assert.That(proposals.First(p => p.ProposalId == prop1).Status, Is.EqualTo("Accepted"));
        Assert.That(proposals.First(p => p.ProposalId == prop2).Status, Is.EqualTo("Rejected"));
    }

    [Test]
    public void TC01_AcceptSecondProposalOnSameJob_ThrowsProposalAlreadyAcceptedException()
    {
        int clientId = CreateTestClient();
        int fl1 = CreateTestFreelancer();
        int fl2 = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId);

        int prop1 = _marketplaceService.SubmitProposal(jobId, fl1, 1800m, "First bid");
        int prop2 = _marketplaceService.SubmitProposal(jobId, fl2, 1900m, "Second bid");
        _marketplaceService.AcceptProposal(prop1, clientId);

        Assert.Throws<ProposalAlreadyAcceptedException>(() =>
            _marketplaceService.AcceptProposal(prop2, clientId));
    }

    // =========================================================================
    // TC02: Business Rule BR2 (Freelancer can submit only one proposal per job)
    // =========================================================================
    [Test]
    public void TC02_SubmitFirstProposal_Succeeds()
    {
        int clientId = CreateTestClient();
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId);

        int proposalId = _marketplaceService.SubmitProposal(jobId, flId, 1500m, "Ready to work");

        Assert.That(proposalId, Is.GreaterThan(0));
    }

    [Test]
    public void TC02_SubmitDuplicateProposalSameJob_ThrowsDuplicateProposalException()
    {
        int clientId = CreateTestClient();
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId);

        _marketplaceService.SubmitProposal(jobId, flId, 1500m, "First proposal");

        Assert.Throws<DuplicateProposalException>(() =>
            _marketplaceService.SubmitProposal(jobId, flId, 1400m, "Duplicate proposal"));
    }

    // =========================================================================
    // TC03: Business Rule BR3 (Review allowed only once, after contract completion)
    // =========================================================================
    [Test]
    public void TC03_SubmitReviewAfterCompletion_Succeeds_AndSecondReviewThrowsDuplicateReviewException()
    {
        int clientId = CreateTestClient(5000m);
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId, 1000m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 1000m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, clientId);

        _marketplaceService.CompleteAndPayContract(contractId, clientId);

        // First review after completion succeeds
        int reviewId = _marketplaceService.SubmitReview(contractId, clientId, 5, "Excellent work!");
        Assert.That(reviewId, Is.GreaterThan(0));

        // Second review on same contract throws DuplicateReviewException
        Assert.Throws<DuplicateReviewException>(() =>
            _marketplaceService.SubmitReview(contractId, clientId, 4, "Second review attempt"));
    }

    [Test]
    public void TC03_SubmitReviewBeforeCompletion_ThrowsInvalidContractStateException()
    {
        int clientId = CreateTestClient(5000m);
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId, 1000m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 1000m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, clientId);

        // Contract is still 'Active' (not Completed)
        Assert.Throws<InvalidContractStateException>(() =>
            _marketplaceService.SubmitReview(contractId, clientId, 5, "Too early!"));
    }

    // =========================================================================
    // TC04: Business Rule BR4 (Commission rate depends on freelancer lifetime tier)
    // =========================================================================
    [Test]
    public void TC04_TieredCommissionCalculation_MatchesAllThreeEarningsTiers()
    {
        using (Assert.EnterMultipleScope())
        {
            // Tier 1 (< $5,000) -> 15%
            Assert.That(_marketplaceService.CalculateCommissionRate(0m), Is.EqualTo(0.15m));
            Assert.That(_marketplaceService.CalculateCommissionRate(4999.99m), Is.EqualTo(0.15m));

            // Tier 2 ($5,000 to $14,999.99) -> 10%
            Assert.That(_marketplaceService.CalculateCommissionRate(5000m), Is.EqualTo(0.10m));
            Assert.That(_marketplaceService.CalculateCommissionRate(14999.99m), Is.EqualTo(0.10m));

            // Tier 3 (>= $15,000) -> 5%
            Assert.That(_marketplaceService.CalculateCommissionRate(15000m), Is.EqualTo(0.05m));
            Assert.That(_marketplaceService.CalculateCommissionRate(25000m), Is.EqualTo(0.05m));
        }
    }

    [Test]
    public void TC04_PaymentDeductsTieredCommission_UpdatesWallets_AndSendsNotification()
    {
        int clientId = CreateTestClient(5000m);
        // Tier 2 freelancer ($6,000 lifetime earnings -> 10% commission)
        int flId = CreateTestFreelancer(65m, startingLifetimeEarnings: 6000m);
        int jobId = CreateTestJob(clientId, 2000m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 2000m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, clientId);

        Contract paid = _marketplaceService.CompleteAndPayContract(contractId, clientId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(paid.Status, Is.EqualTo("Completed"));
            Assert.That(paid.IsPaid, Is.True);
            Assert.That(paid.CommissionRate, Is.EqualTo(0.10m));
            Assert.That(paid.CommissionAmount, Is.EqualTo(200.00m));
            Assert.That(paid.NetPayout, Is.EqualTo(1800.00m));
        }

        Client updatedClient = _authService.GetClientProfile(clientId);
        Freelancer updatedFl = _authService.GetFreelancerProfile(flId);
        List<Notification> notes = _authService.GetUserNotifications(flId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(updatedClient.WalletBalance, Is.EqualTo(3000.00m));
            Assert.That(updatedFl.WalletBalance, Is.EqualTo(1800.00m));
            Assert.That(updatedFl.LifetimeEarnings, Is.EqualTo(7800.00m));
            Assert.That(notes.Count, Is.EqualTo(1));
        }
    }

    // =========================================================================
    // TC05: Core Logic (Contract lifecycle transitions & Skill match calculations)
    // =========================================================================
    [Test]
    public void TC05_SkillMatchScoreCalculation_ReturnsExpectedPercentages()
    {
        List<string> required = ["C#", "T-SQL", "Azure", "Docker"];

        // Set 1: 2 of 4 skills match -> 50%
        decimal scoreHalf = _marketplaceService.CalculateSkillMatchScore(
            required,
            ["C#", "T-SQL", "React"]);
        Assert.That(scoreHalf, Is.EqualTo(50.00m));

        // Set 2: 3 of 4 skills match (case-insensitive) -> 75%
        decimal scoreThreeQuarters = _marketplaceService.CalculateSkillMatchScore(
            required,
            ["c#", "azure", "DOCKER"]);
        Assert.That(scoreThreeQuarters, Is.EqualTo(75.00m));
    }

    [Test]
    public void TC05_ContractLifecycle_ActiveToCancelled_PreventsPayment()
    {
        int clientId = CreateTestClient(5000m);
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId, 1200m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 1200m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, clientId);

        _marketplaceService.CancelContract(contractId, clientId);

        Assert.Throws<InvalidContractStateException>(() =>
            _marketplaceService.CompleteAndPayContract(contractId, clientId));
    }

    [Test]
    public void TC05_ProposalsRankedBySkillMatch_OrdersHighestMatchFirst()
    {
        int clientId = CreateTestClient();
        int flLowMatch = CreateTestFreelancer();
        int flHighMatch = CreateTestFreelancer();

        // Job requires Skill 1 (C#) and Skill 2 (T-SQL)
        int jobId = CreateTestJob(clientId, 2500m, [1, 2]);

        _marketplaceService.AddOrUpdateFreelancerSkill(flLowMatch, 1, 4);  // 50% match
        _marketplaceService.AddOrUpdateFreelancerSkill(flHighMatch, 1, 5); // 100% match
        _marketplaceService.AddOrUpdateFreelancerSkill(flHighMatch, 2, 5);

        _marketplaceService.SubmitProposal(jobId, flLowMatch, 2200m, "Partial skill match");
        _marketplaceService.SubmitProposal(jobId, flHighMatch, 2400m, "Full skill match");

        List<Proposal> ranked = _marketplaceService.GetRankedProposalsForJob(jobId, clientId);

        Assert.That(ranked.Count, Is.EqualTo(2));
        Assert.That(ranked[0].FreelancerId, Is.EqualTo(flHighMatch));
        Assert.That(ranked[0].SkillMatchScore, Is.EqualTo(100.00m));
        Assert.That(ranked[1].FreelancerId, Is.EqualTo(flLowMatch));
        Assert.That(ranked[1].SkillMatchScore, Is.EqualTo(50.00m));
    }

    // =========================================================================
    // TC06: Reports R1–R3 return expected results
    // =========================================================================
    [Test]
    public void TC06_Reports_R1_R2_R3_ReturnValidData()
    {
        // R1: Top freelancers ordered by LifetimeEarnings DESC
        List<TopFreelancerReportRow> r1 = _adminService.GetTopFreelancersReport();
        Assert.That(r1, Is.Not.Empty);
        for (int i = 1; i < r1.Count; i++)
        {
            Assert.That(r1[i - 1].LifetimeEarnings, Is.GreaterThanOrEqualTo(r1[i].LifetimeEarnings));
        }

        // R2: Job fill rate percentage between 0 and 100
        JobFillRateReportRow r2 = _adminService.GetJobFillRateReport();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(r2.TotalJobsPosted, Is.GreaterThan(0));
            Assert.That(r2.FillRatePercentage, Is.InRange(0m, 100m));
        }

        // R3: Skill demand vs supply returns master skills with calculated gap
        List<SkillDemandSupplyRow> r3 = _adminService.GetSkillDemandSupplyReport();
        Assert.That(r3, Is.Not.Empty);
        Assert.That(r3[0].DemandSupplyGap, Is.EqualTo(r3[0].JobDemandCount - r3[0].FreelancerSupplyCount));
    }

    // =========================================================================
    // TC07: Not-Found Exceptions when non-existent IDs are used
    // =========================================================================
    [Test]
    public void TC07_NonExistentIds_RaiseRecordNotFoundException()
    {
        const int missingId = 999999;

        Assert.Throws<RecordNotFoundException>(() => _marketplaceService.GetJobDetails(missingId));
        Assert.Throws<RecordNotFoundException>(() => _authService.GetClientProfile(missingId));
        Assert.Throws<RecordNotFoundException>(() => _authService.GetFreelancerProfile(missingId));
        Assert.Throws<RecordNotFoundException>(() => _marketplaceService.AcceptProposal(missingId, 2));
        Assert.Throws<RecordNotFoundException>(() => _marketplaceService.CompleteAndPayContract(missingId, 2));
    }

    // =========================================================================
    // TC08: Input Validation & Insufficient Funds
    // =========================================================================
    [Test]
    public void TC08_InvalidInputs_RaiseValidationException()
    {
        int clientId = CreateTestClient();
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId);

        Assert.Throws<ValidationException>(() =>
            _authService.RegisterClient("", "bad-email", "123", null, -50m));

        Assert.Throws<ValidationException>(() =>
            _marketplaceService.PostJob(clientId, "", "Desc", 500m, [1]));

        Assert.Throws<ValidationException>(() =>
            _marketplaceService.PostJob(clientId, "Title", "Desc", -100m, [1]));

        Assert.Throws<ValidationException>(() =>
            _marketplaceService.SubmitProposal(jobId, flId, 0m, "Zero bid"));

        Assert.Throws<ValidationException>(() =>
            _marketplaceService.AddOrUpdateFreelancerSkill(flId, 1, 7)); // Proficiency must be 1..5
    }

    [Test]
    public void TC08_InsufficientClientWalletBalance_ThrowsInsufficientFundsException()
    {
        int brokeClientId = CreateTestClient(initialDeposit: 100m);
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(brokeClientId, budget: 1500m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 1500m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, brokeClientId);

        Assert.Throws<InsufficientFundsException>(() =>
            _marketplaceService.CompleteAndPayContract(contractId, brokeClientId));
    }

    // =========================================================================
    // TC09: Auth, Registration, PasswordHasher, Wallet Top-Up & Notifications
    // =========================================================================
    [Test]
    public void TC09_Auth_LoginRegisterTopUpAndNotifications_AllWork()
    {
        string clientEmail = $"auth.client.{Guid.NewGuid():N}@test.com";
        int clientId = _authService.RegisterClient("Auth Client", clientEmail, "Pass@123", "Acme", 1000m);
        _createdUserIds.Add(clientId);

        // Login success & failure
        User loggedIn = _authService.Login(clientEmail, "Pass@123");
        Assert.That(loggedIn.UserId, Is.EqualTo(clientId));
        Assert.That(loggedIn.Role, Is.EqualTo("Client"));

        Assert.Throws<AuthenticationException>(() => _authService.Login(clientEmail, "WrongPass"));
        Assert.Throws<AuthenticationException>(() => _authService.Login("nobody@test.com", "Pass@123"));
        Assert.Throws<ValidationException>(() => _authService.Login("", ""));

        // Duplicate email registration blocked
        Assert.Throws<ValidationException>(() =>
            _authService.RegisterClient("Dup", clientEmail, "Pass@123", null, 0m));

        // Top-up wallet
        _authService.TopUpClientWallet(clientId, 500m);
        Assert.That(_authService.GetClientProfile(clientId).WalletBalance, Is.EqualTo(1500m));
        Assert.Throws<ValidationException>(() => _authService.TopUpClientWallet(clientId, 0m));

        // Notifications read & mark as read
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId, 400m);
        int propId = _marketplaceService.SubmitProposal(jobId, flId, 400m, "Bid");
        int contractId = _marketplaceService.AcceptProposal(propId, clientId);
        _marketplaceService.CompleteAndPayContract(contractId, clientId);

        List<Notification> unread = _authService.GetUserNotifications(flId, markAsRead: true);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(unread, Has.Count.EqualTo(1));
            Assert.That(_authService.GetUserNotifications(flId).First().IsRead, Is.True);
        }
    }

    // =========================================================================
    // TC10: Admin Service Operations (Ledger, Lists, Skills, Cancel Open Job)
    // =========================================================================
    [Test]
    public void TC10_AdminService_LedgerListsSkillsAndCancelJob_AllWork()
    {
        // Ledger & directory lists
        PlatformLedgerSummary ledger = _adminService.GetPlatformLedgerSummary();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ledger.TotalContracts, Is.GreaterThanOrEqualTo(0));
            Assert.That(_adminService.GetAllClients(), Is.Not.Empty);
            Assert.That(_adminService.GetAllFreelancers(), Is.Not.Empty);
            Assert.That(_adminService.GetAllJobs(), Is.Not.Empty);
        }

        // Add master skill & duplicate validation
        string skillName = $"Skill_{Guid.NewGuid():N}".Substring(0, 18);
        int skillId = _adminService.AddMasterSkill(skillName);
        Assert.That(skillId, Is.GreaterThan(0));
        Assert.Throws<ValidationException>(() => _adminService.AddMasterSkill(skillName));
        Assert.Throws<ValidationException>(() => _adminService.AddMasterSkill("  "));

        // Cancel open job
        int clientId = CreateTestClient();
        int jobId = CreateTestJob(clientId);
        _adminService.CancelOpenJob(jobId);
        Assert.That(_marketplaceService.GetJobDetails(jobId).Status, Is.EqualTo("Cancelled"));
        Assert.Throws<InvalidContractStateException>(() => _adminService.CancelOpenJob(jobId));

        // Cleanup the added skill
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlCommand cmd = new("DELETE FROM Skills WHERE SkillId = @Id;", conn);
        cmd.Parameters.AddWithValue("@Id", skillId);
        cmd.ExecuteNonQuery();
    }

    // =========================================================================
    // TC11: Marketplace Read Endpoints (Browse, MyJobs, MyProposals, Reviews)
    // =========================================================================
    [Test]
    public void TC11_Marketplace_ReadMethodsAndAuthorizationChecks()
    {
        int clientId = CreateTestClient(5000m);
        int otherClientId = CreateTestClient(5000m);
        int flId = CreateTestFreelancer();
        int jobId = CreateTestJob(clientId, 800m);

        Assert.That(_marketplaceService.GetAvailableSkills(), Is.Not.Empty);
        Assert.That(_marketplaceService.BrowseOpenJobs().Any(j => j.JobId == jobId), Is.True);
        Assert.That(_marketplaceService.GetClientJobs(clientId).Any(j => j.JobId == jobId), Is.True);

        int propId = _marketplaceService.SubmitProposal(jobId, flId, 800m, "Cover letter");
        Assert.That(_marketplaceService.GetFreelancerProposals(flId).Any(p => p.ProposalId == propId), Is.True);

        // Authorization check: another client cannot view or accept proposals
        Assert.Throws<AuthenticationException>(() =>
            _marketplaceService.GetRankedProposalsForJob(jobId, otherClientId));
        Assert.Throws<AuthenticationException>(() =>
            _marketplaceService.AcceptProposal(propId, otherClientId));

        int contractId = _marketplaceService.AcceptProposal(propId, clientId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_marketplaceService.GetClientContracts(clientId).Any(c => c.ContractId == contractId), Is.True);
            Assert.That(_marketplaceService.GetFreelancerContracts(flId).Any(c => c.ContractId == contractId), Is.True);
        }

        _marketplaceService.CompleteAndPayContract(contractId, clientId);
        _marketplaceService.SubmitReview(contractId, clientId, 5, "Great delivery");
        Assert.That(_marketplaceService.GetFreelancerReviews(flId), Has.Count.EqualTo(1));
    }

    // =========================================================================
    // TC12: Entity Constructors & Validation Setters
    // =========================================================================
    [Test]
    public void TC12_Entities_DefaultConstructorsAndValidationSetters()
    {
        // Exercise default constructors
        _ = new User();
        _ = new Client();
        _ = new Freelancer();
        _ = new Skill();
        _ = new Job();
        _ = new Proposal();
        _ = new Contract();
        _ = new Review();
        _ = new Notification();

        // Exercise invalid setter branches
        Assert.Throws<ArgumentException>(() => new User { UserId = -1 });
        Assert.Throws<ArgumentException>(() => new User { Role = "InvalidRole" });
        Assert.Throws<ArgumentException>(() => new Client { WalletBalance = -10m });
        Assert.Throws<ArgumentException>(() => new Freelancer { HourlyRate = 0m });
        Assert.Throws<ArgumentException>(() => new Skill { ProficiencyLevel = 6 });
        Assert.Throws<ArgumentException>(() => new Job { Budget = -5m });
        Assert.Throws<ArgumentException>(() => new Proposal { BidAmount = 0m });
        Assert.Throws<ArgumentException>(() => new Contract { AgreedAmount = 0m });
        Assert.Throws<ArgumentException>(() => new Review { Rating = 6 });
        Assert.Throws<ArgumentException>(() => new Notification { Message = "" });
    }
}