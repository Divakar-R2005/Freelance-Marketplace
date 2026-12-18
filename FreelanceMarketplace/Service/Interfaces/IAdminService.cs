using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Service.Interfaces;

public interface IAdminService
{
    List<TopFreelancerReportRow> GetTopFreelancersReport();
    JobFillRateReportRow GetJobFillRateReport();
    List<SkillDemandSupplyRow> GetSkillDemandSupplyReport();
    PlatformLedgerSummary GetPlatformLedgerSummary();
    int AddMasterSkill(string skillName);
    List<Client> GetAllClients();
    List<Freelancer> GetAllFreelancers();
    List<Job> GetAllJobs();
    void CancelOpenJob(int jobId);
}