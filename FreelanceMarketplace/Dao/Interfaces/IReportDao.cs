namespace FreelanceMarketplace.Dao.Interfaces;

public record TopFreelancerReportRow(
    int FreelancerId,
    string FullName,
    string Email,
    decimal HourlyRate,
    decimal LifetimeEarnings,
    int CompletedContracts,
    decimal AverageRating,
    int TotalReviews);

public record JobFillRateReportRow(
    int TotalJobsPosted,
    int FilledJobs,
    int OpenJobs,
    int CancelledJobs,
    decimal FillRatePercentage);

public record SkillDemandSupplyRow(
    int SkillId,
    string SkillName,
    int JobDemandCount,
    int FreelancerSupplyCount,
    int DemandSupplyGap);

public record PlatformLedgerSummary(
    int TotalContracts,
    decimal GrossVolumeProcessed,
    decimal TotalPlatformRevenue,
    decimal TotalPaidToFreelancers);

public interface IReportDao
{
    List<TopFreelancerReportRow> GetTopFreelancersReport(); // R1
    JobFillRateReportRow GetJobFillRateReport();            // R2
    List<SkillDemandSupplyRow> GetSkillDemandSupplyReport(); // R3
    PlatformLedgerSummary GetPlatformLedgerSummary();        // Admin Bonus
}