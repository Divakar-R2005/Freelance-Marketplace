using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class ReportDaoImpl : IReportDao
{
    // R1: Queries the SQL View vw_FreelancerPerformance
    public List<TopFreelancerReportRow> GetTopFreelancersReport()
    {
        const string sql = @"
            SELECT FreelancerId, FullName, Email, HourlyRate, LifetimeEarnings,
                   CompletedContracts, AverageRating, TotalReviews
            FROM vw_FreelancerPerformance
            ORDER BY LifetimeEarnings DESC, AverageRating DESC;";

        List<TopFreelancerReportRow> results = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new TopFreelancerReportRow(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetDecimal(4),
                reader.GetInt32(5),
                reader.GetDecimal(6),
                reader.GetInt32(7)
            ));
        }
        return results;
    }

    // R2: Job fill rate
    public JobFillRateReportRow GetJobFillRateReport()
    {
        const string sql = @"
            SELECT
                COUNT(*) AS TotalJobsPosted,
                ISNULL(SUM(CASE WHEN Status IN ('InProgress', 'Completed') THEN 1 ELSE 0 END), 0) AS FilledJobs,
                ISNULL(SUM(CASE WHEN Status = 'Open' THEN 1 ELSE 0 END), 0) AS OpenJobs,
                ISNULL(SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END), 0) AS CancelledJobs,
                CAST(
                    CASE
                        WHEN COUNT(*) = 0 THEN 0
                        ELSE (SUM(CASE WHEN Status IN ('InProgress', 'Completed') THEN 1.0 ELSE 0.0 END) / COUNT(*)) * 100
                    END AS DECIMAL(5, 2)
                ) AS FillRatePercentage
            FROM Jobs;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        reader.Read();
        return new JobFillRateReportRow(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetDecimal(4)
        );
    }

    // R3: Skill demand compared with skill supply
    public List<SkillDemandSupplyRow> GetSkillDemandSupplyReport()
    {
        const string sql = @"
            SELECT
                s.SkillId,
                s.SkillName,
                COUNT(DISTINCT js.JobId) AS JobDemandCount,
                COUNT(DISTINCT fs.FreelancerId) AS FreelancerSupplyCount,
                (COUNT(DISTINCT js.JobId) - COUNT(DISTINCT fs.FreelancerId)) AS DemandSupplyGap
            FROM Skills s
            LEFT JOIN JobSkills js ON s.SkillId = js.SkillId
            LEFT JOIN FreelancerSkills fs ON s.SkillId = fs.SkillId
            GROUP BY s.SkillId, s.SkillName
            ORDER BY DemandSupplyGap DESC, JobDemandCount DESC;";

        List<SkillDemandSupplyRow> results = [];
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            results.Add(new SkillDemandSupplyRow(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4)
            ));
        }
        return results;
    }

    public PlatformLedgerSummary GetPlatformLedgerSummary()
    {
        const string sql = @"
            SELECT
                COUNT(*) AS TotalContracts,
                ISNULL(SUM(CASE WHEN IsPaid = 1 THEN AgreedAmount ELSE 0.00 END), 0.00) AS GrossVolumeProcessed,
                ISNULL(SUM(CASE WHEN IsPaid = 1 THEN CommissionAmount ELSE 0.00 END), 0.00) AS TotalPlatformRevenue,
                ISNULL(SUM(CASE WHEN IsPaid = 1 THEN NetPayout ELSE 0.00 END), 0.00) AS TotalPaidToFreelancers
            FROM Contracts;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        reader.Read();
        return new PlatformLedgerSummary(
            reader.GetInt32(0),
            reader.GetDecimal(1),
            reader.GetDecimal(2),
            reader.GetDecimal(3)
        );
    }
}