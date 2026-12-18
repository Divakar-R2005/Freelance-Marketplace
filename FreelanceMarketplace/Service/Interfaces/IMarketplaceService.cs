using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Service.Interfaces;

public interface IMarketplaceService
{
    // FR1: Freelancer Skills
    List<Skill> GetAvailableSkills();
    void AddOrUpdateFreelancerSkill(int freelancerId, int skillId, int proficiencyLevel);

    // FR2: Jobs
    int PostJob(int clientId, string title, string description, decimal budget, List<int> requiredSkillIds);
    List<Job> BrowseOpenJobs();
    List<Job> GetClientJobs(int clientId);
    Job GetJobDetails(int jobId);

    // FR3: Proposals & Skill Match Ranking
    int SubmitProposal(int jobId, int freelancerId, decimal bidAmount, string? coverLetter);
    List<Proposal> GetRankedProposalsForJob(int jobId, int requestingClientId);
    List<Proposal> GetFreelancerProposals(int freelancerId);
    decimal CalculateSkillMatchScore(List<string> requiredSkills, List<string> freelancerSkills);

    // FR4: Contract Lifecycle, Tiered Commission & Payment
    int AcceptProposal(int proposalId, int requestingClientId);
    Contract CompleteAndPayContract(int contractId, int requestingClientId);
    void CancelContract(int contractId, int requestingUserId);
    List<Contract> GetClientContracts(int clientId);
    List<Contract> GetFreelancerContracts(int freelancerId);
    decimal CalculateCommissionRate(decimal lifetimeEarnings);

    // FR5: Post-Contract Reviews
    int SubmitReview(int contractId, int clientId, int rating, string? comment);
    List<Review> GetFreelancerReviews(int freelancerId);
}