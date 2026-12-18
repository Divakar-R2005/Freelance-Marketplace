using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Dao.Interfaces;

public interface IJobDao
{
    int CreateJob(Job job, List<int> requiredSkillIds);
    Job? GetJobById(int jobId);
    List<Job> GetAllOpenJobs();
    List<Job> GetJobsByClientId(int clientId);
    List<Job> GetAllJobs();
    List<Skill> GetJobRequiredSkills(int jobId);
    void UpdateJobStatus(int jobId, string status);
}