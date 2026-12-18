USE FreelanceMarketplaceDB;

-- ============================================================================
-- REPORT R1: Top Freelancers by Earnings and Rating (Uses vw_FreelancerPerformance)
-- ============================================================================
SELECT
    FreelancerId,
    FullName,
    Email,
    HourlyRate,
    LifetimeEarnings,
    CompletedContracts,
    AverageRating,
    TotalReviews
FROM vw_FreelancerPerformance
ORDER BY LifetimeEarnings DESC, AverageRating DESC;


-- ============================================================================
-- REPORT R2: Job Fill Rate (Overall and By Status)
-- ============================================================================
SELECT
    COUNT(*) AS TotalJobsPosted,
    SUM(CASE WHEN Status IN ('InProgress', 'Completed') THEN 1 ELSE 0 END) AS FilledJobs,
    SUM(CASE WHEN Status = 'Open' THEN 1 ELSE 0 END) AS OpenJobs,
    SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END) AS CancelledJobs,
    CAST(
        CASE
            WHEN COUNT(*) = 0 THEN 0
            ELSE (SUM(CASE WHEN Status IN ('InProgress', 'Completed') THEN 1.0 ELSE 0.0 END) / COUNT(*)) * 100
        END AS DECIMAL(5, 2)
    ) AS FillRatePercentage
FROM Jobs;


-- ============================================================================
-- REPORT R3: Skill Demand (Jobs Requiring Skill) vs. Skill Supply (Freelancers Having Skill)
-- ============================================================================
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
ORDER BY DemandSupplyGap DESC, JobDemandCount DESC;


-- ============================================================================
-- ADMIN BONUS QUERY: Platform Revenue & Contract Ledger Summary
-- ============================================================================
SELECT
    COUNT(*) AS TotalContracts,
    SUM(CASE WHEN IsPaid = 1 THEN AgreedAmount ELSE 0.00 END) AS GrossVolumeProcessed,
    SUM(CASE WHEN IsPaid = 1 THEN CommissionAmount ELSE 0.00 END) AS TotalPlatformRevenue,
    SUM(CASE WHEN IsPaid = 1 THEN NetPayout ELSE 0.00 END) AS TotalPaidToFreelancers
FROM Contracts;



select name from sys.tables
select*from users
select*from jobs
select*from skills order by skillid