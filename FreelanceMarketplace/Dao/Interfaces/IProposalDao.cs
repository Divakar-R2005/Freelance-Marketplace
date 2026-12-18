using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Dao.Interfaces;

public interface IProposalDao
{
    int SubmitProposal(Proposal proposal);
    Proposal? GetProposalById(int proposalId);
    bool HasFreelancerApplied(int jobId, int freelancerId);
    List<Proposal> GetProposalsByJobId(int jobId);
    List<Proposal> GetProposalsByFreelancerId(int freelancerId);
    int AcceptProposalAndCreateContract(int proposalId, int jobId, int freelancerId, decimal agreedAmount);
}