using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Service.Interfaces;

namespace FreelanceMarketplace.Service.Implementations;

public class MarketplaceServiceImpl(
    IUserDao userDao,
    IJobDao jobDao,
    IProposalDao proposalDao,
    IContractDao contractDao,
    IReviewDao reviewDao) : IMarketplaceService
{
    private readonly IUserDao _userDao = userDao;
    private readonly IJobDao _jobDao = jobDao;
    private readonly IProposalDao _proposalDao = proposalDao;
    private readonly IContractDao _contractDao = contractDao;
    private readonly IReviewDao _reviewDao = reviewDao;

    // =========================================================================
    // FR1: Freelancer Skills
    // =========================================================================
    public List<Skill> GetAvailableSkills() => _userDao.GetAllSkills();

    public void AddOrUpdateFreelancerSkill(int freelancerId, int skillId, int proficiencyLevel)
    {
        if (proficiencyLevel < 1 || proficiencyLevel > 5)
            throw new ValidationException("Proficiency level must be between 1 and 5.");

        if (_userDao.GetFreelancerById(freelancerId) == null)
            throw new RecordNotFoundException($"Freelancer with ID {freelancerId} not found.");

        _userDao.AssignSkillToFreelancer(freelancerId, skillId, proficiencyLevel);
    }

    // =========================================================================
    // FR2: Jobs
    // =========================================================================
    public int PostJob(int clientId, string title, string description, decimal budget, List<int> requiredSkillIds)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ValidationException("Job title cannot be empty.");
        if (string.IsNullOrWhiteSpace(description))
            throw new ValidationException("Job description cannot be empty.");
        if (budget <= 0m)
            throw new ValidationException("Job budget must be greater than zero.");
        if (requiredSkillIds == null || requiredSkillIds.Count == 0)
            throw new ValidationException("At least one required skill must be selected.");

        if (_userDao.GetClientById(clientId) == null)
            throw new RecordNotFoundException($"Client with ID {clientId} not found.");

        Job job = new(clientId, title.Trim(), description.Trim(), budget);
        return _jobDao.CreateJob(job, requiredSkillIds);
    }

    public List<Job> BrowseOpenJobs() => _jobDao.GetAllOpenJobs();

    public List<Job> GetClientJobs(int clientId) => _jobDao.GetJobsByClientId(clientId);

    public Job GetJobDetails(int jobId)
    {
        return _jobDao.GetJobById(jobId)
            ?? throw new RecordNotFoundException($"Job with ID {jobId} was not found.");
    }

    // =========================================================================
    // FR3: Proposals & Skill Match Ranking (Enforces BR2)
    // =========================================================================
    public int SubmitProposal(int jobId, int freelancerId, decimal bidAmount, string? coverLetter)
    {
        if (bidAmount <= 0m)
            throw new ValidationException("Bid amount must be greater than zero.");

        Job job = _jobDao.GetJobById(jobId)
            ?? throw new RecordNotFoundException($"Job with ID {jobId} was not found.");

        if (job.Status != "Open")
            throw new InvalidContractStateException($"Job '{job.Title}' is no longer open for proposals (Status: {job.Status}).");

        if (_userDao.GetFreelancerById(freelancerId) == null)
            throw new RecordNotFoundException($"Freelancer with ID {freelancerId} was not found.");

        // BR2: A freelancer can submit only one proposal per job
        if (_proposalDao.HasFreelancerApplied(jobId, freelancerId))
            throw new DuplicateProposalException("You have already submitted a proposal for this job (BR2).");

        Proposal proposal = new(jobId, freelancerId, bidAmount, coverLetter);
        return _proposalDao.SubmitProposal(proposal);
    }

    public List<Proposal> GetRankedProposalsForJob(int jobId, int requestingClientId)
    {
        Job job = _jobDao.GetJobById(jobId)
            ?? throw new RecordNotFoundException($"Job with ID {jobId} was not found.");

        if (job.ClientId != requestingClientId)
            throw new AuthenticationException("You can only view proposals for jobs you posted.");

        List<string> requiredSkillNames = job.RequiredSkills.Select(s => s.SkillName).ToList();
        List<Proposal> proposals = _proposalDao.GetProposalsByJobId(jobId);

        foreach (Proposal proposal in proposals)
        {
            proposal.SkillMatchScore = CalculateSkillMatchScore(requiredSkillNames, proposal.FreelancerSkills);
        }

        // Rank descending by Skill Match Score, then ascending by BidAmount as tie-breaker
        return [.. proposals
            .OrderByDescending(p => p.SkillMatchScore)
            .ThenBy(p => p.BidAmount)];
    }

    public List<Proposal> GetFreelancerProposals(int freelancerId)
        => _proposalDao.GetProposalsByFreelancerId(freelancerId);

    public decimal CalculateSkillMatchScore(List<string> requiredSkills, List<string> freelancerSkills)
    {
        if (requiredSkills == null || requiredSkills.Count == 0)
            return 100.00m;

        HashSet<string> freelancerSet = new(freelancerSkills, StringComparer.OrdinalIgnoreCase);
        int matched = requiredSkills.Count(req => freelancerSet.Contains(req));

        return Math.Round((decimal)matched / requiredSkills.Count * 100m, 2);
    }

    // =========================================================================
    // FR4: Contract Lifecycle, Tiered Commission & Payment (Enforces BR1 & BR4)
    // =========================================================================
    public int AcceptProposal(int proposalId, int requestingClientId)
    {
        Proposal proposal = _proposalDao.GetProposalById(proposalId)
            ?? throw new RecordNotFoundException($"Proposal with ID {proposalId} was not found.");

        Job job = _jobDao.GetJobById(proposal.JobId)
            ?? throw new RecordNotFoundException($"Job with ID {proposal.JobId} was not found.");

        if (job.ClientId != requestingClientId)
            throw new AuthenticationException("You are not authorized to accept proposals for this job.");

        // BR1: Only one proposal can be accepted per job
        if (job.Status != "Open" || _contractDao.GetContractByJobId(job.JobId) != null)
            throw new ProposalAlreadyAcceptedException($"Job '{job.Title}' already has an accepted proposal/contract (BR1).");

        if (proposal.Status != "Pending")
            throw new ProposalAlreadyAcceptedException($"Proposal ID {proposalId} cannot be accepted (Status: {proposal.Status}).");

        return _proposalDao.AcceptProposalAndCreateContract(
            proposal.ProposalId,
            proposal.JobId,
            proposal.FreelancerId,
            proposal.BidAmount);
    }

    public Contract CompleteAndPayContract(int contractId, int requestingClientId)
    {
        Contract contract = _contractDao.GetContractById(contractId)
            ?? throw new RecordNotFoundException($"Contract with ID {contractId} was not found.");

        if (contract.ClientId != requestingClientId)
            throw new AuthenticationException("You are not authorized to pay for this contract.");

        if (contract.Status == "Completed" || contract.IsPaid)
            throw new InvalidContractStateException($"Contract ID {contractId} is already completed and paid.");

        if (contract.Status == "Cancelled")
            throw new InvalidContractStateException($"Contract ID {contractId} was cancelled and cannot be paid.");

        Freelancer freelancer = _userDao.GetFreelancerById(contract.FreelancerId)
            ?? throw new RecordNotFoundException($"Freelancer ID {contract.FreelancerId} not found.");

        Client client = _userDao.GetClientById(requestingClientId)
            ?? throw new RecordNotFoundException($"Client ID {requestingClientId} not found.");

        if (client.WalletBalance < contract.AgreedAmount)
        {
            throw new InsufficientFundsException(
                $"Insufficient wallet balance (${client.WalletBalance:N2}) to pay ${contract.AgreedAmount:N2}. Please top up your wallet first.");
        }

        // BR4: Commission rate depends on freelancer's lifetime earnings tier
        decimal commissionRate = CalculateCommissionRate(freelancer.LifetimeEarnings);
        decimal commissionAmount = Math.Round(contract.AgreedAmount * commissionRate, 2);
        decimal netPayout = contract.AgreedAmount - commissionAmount;

        string notificationMsg =
            $"Payment received for \"{contract.JobTitle}\": ${netPayout:N2} credited to your wallet after ${commissionAmount:N2} ({commissionRate * 100:0.##}%) platform fee.";

        _contractDao.CompleteAndPayContract(
            contract.ContractId,
            contract.JobId,
            requestingClientId,
            contract.FreelancerId,
            contract.AgreedAmount,
            commissionRate,
            commissionAmount,
            netPayout,
            notificationMsg);

        return _contractDao.GetContractById(contractId)!;
    }

    public void CancelContract(int contractId, int requestingUserId)
    {
        Contract contract = _contractDao.GetContractById(contractId)
            ?? throw new RecordNotFoundException($"Contract with ID {contractId} was not found.");

        if (contract.ClientId != requestingUserId && contract.FreelancerId != requestingUserId)
            throw new AuthenticationException("You are not a party to this contract.");

        if (contract.Status == "Completed" || contract.IsPaid)
            throw new InvalidContractStateException("Completed/paid contracts cannot be cancelled.");

        if (contract.Status == "Cancelled")
            throw new InvalidContractStateException("Contract is already cancelled.");

        _contractDao.UpdateContractStatus(contractId, "Cancelled");
        _jobDao.UpdateJobStatus(contract.JobId, "Cancelled");
    }

    public List<Contract> GetClientContracts(int clientId) => _contractDao.GetContractsByClientId(clientId);

    public List<Contract> GetFreelancerContracts(int freelancerId) => _contractDao.GetContractsByFreelancerId(freelancerId);

    /// <summary>
    /// BR4 Tiered Commission Schedule:
    /// - Tier 1 (< $5,000 lifetime earnings): 15% (0.15)
    /// - Tier 2 ($5,000 to $14,999.99):      10% (0.10)
    /// - Tier 3 (>= $15,000 lifetime earnings): 5% (0.05)
    /// </summary>
    public decimal CalculateCommissionRate(decimal lifetimeEarnings)
    {
        if (lifetimeEarnings >= 15000m)
            return 0.05m;
        if (lifetimeEarnings >= 5000m)
            return 0.10m;
        return 0.15m;
    }

    // =========================================================================
    // FR5: Post-Contract Reviews (Enforces BR3)
    // =========================================================================
    public int SubmitReview(int contractId, int clientId, int rating, string? comment)
    {
        if (rating < 1 || rating > 5)
            throw new ValidationException("Rating must be between 1 and 5.");

        Contract contract = _contractDao.GetContractById(contractId)
            ?? throw new RecordNotFoundException($"Contract with ID {contractId} was not found.");

        if (contract.ClientId != clientId)
            throw new AuthenticationException("You can only review contracts for your own jobs.");

        // BR3: Review allowed only after contract is completed
        if (contract.Status != "Completed" || !contract.IsPaid)
            throw new InvalidContractStateException("Reviews can only be submitted after the contract is completed and paid (BR3).");

        // BR3: Review allowed only once per contract
        if (_reviewDao.ReviewExistsForContract(contractId))
            throw new DuplicateReviewException($"A review has already been submitted for Contract ID {contractId} (BR3).");

        Review review = new(contractId, clientId, contract.FreelancerId, rating, comment);
        return _reviewDao.AddReview(review);
    }

    public List<Review> GetFreelancerReviews(int freelancerId) => _reviewDao.GetReviewsByFreelancerId(freelancerId);
}