using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Dao.Interfaces;

public interface IContractDao
{
    Contract? GetContractById(int contractId);
    Contract? GetContractByJobId(int jobId);
    List<Contract> GetContractsByClientId(int clientId);
    List<Contract> GetContractsByFreelancerId(int freelancerId);
    void UpdateContractStatus(int contractId, string newStatus);
    void CompleteAndPayContract(
        int contractId,
        int jobId,
        int clientId,
        int freelancerId,
        decimal agreedAmount,
        decimal commissionRate,
        decimal commissionAmount,
        decimal netPayout,
        string notificationMessage);
}