using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Service.Interfaces;

namespace FreelanceMarketplace.Service.Implementations;

public class AdminServiceImpl(IReportDao reportDao, IUserDao userDao, IJobDao jobDao) : IAdminService
{
    private readonly IReportDao _reportDao = reportDao;
    private readonly IUserDao _userDao = userDao;
    private readonly IJobDao _jobDao = jobDao;

    public List<TopFreelancerReportRow> GetTopFreelancersReport() => _reportDao.GetTopFreelancersReport();

    public JobFillRateReportRow GetJobFillRateReport() => _reportDao.GetJobFillRateReport();

    public List<SkillDemandSupplyRow> GetSkillDemandSupplyReport() => _reportDao.GetSkillDemandSupplyReport();

    public PlatformLedgerSummary GetPlatformLedgerSummary() => _reportDao.GetPlatformLedgerSummary();

    public int AddMasterSkill(string skillName)
    {
        if (string.IsNullOrWhiteSpace(skillName))
            throw new ValidationException("Skill name cannot be empty.");

        return _userDao.AddSkill(skillName.Trim());
    }

    public List<Client> GetAllClients() => _userDao.GetAllClients();

    public List<Freelancer> GetAllFreelancers() => _userDao.GetAllFreelancers();

    public List<Job> GetAllJobs() => _jobDao.GetAllJobs();

    public void CancelOpenJob(int jobId)
    {
        Job job = _jobDao.GetJobById(jobId)
            ?? throw new RecordNotFoundException($"Job with ID {jobId} was not found.");

        if (job.Status != "Open")
            throw new InvalidContractStateException($"Only 'Open' jobs can be cancelled by Admin (Current status: {job.Status}).");

        _jobDao.UpdateJobStatus(jobId, "Cancelled");
    }
}