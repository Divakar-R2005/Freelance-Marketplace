CREATE DATABASE FreelanceMarketplaceTestDB;
USE FreelanceMarketplaceTestDB;

-- ============================================================================
-- 1. USERS (Unified Authentication & Role Management)
--    - UNIQUE Email ensures no email can register as both Client and Freelancer.
--    - Filtered Unique Index enforces that ONLY ONE Admin can ever exist.
-- ============================================================================
CREATE TABLE Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(256) NOT NULL,
    Role NVARCHAR(20) NOT NULL CHECK (Role IN ('Admin', 'Client', 'Freelancer')),
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);


CREATE UNIQUE INDEX UQ_SingleAdmin
ON Users(Role)
WHERE Role = 'Admin';


-- ============================================================================
-- 2. CLIENTS (1:1 with Users where Role = 'Client')
-- ============================================================================
CREATE TABLE Clients (
    ClientId INT PRIMARY KEY, -- Matches Users.UserId
    FullName NVARCHAR(100) NOT NULL,
    CompanyName NVARCHAR(100) NULL,
    WalletBalance DECIMAL(14, 2) NOT NULL DEFAULT 0.00 CHECK (WalletBalance >= 0),
    CONSTRAINT FK_Clients_Users FOREIGN KEY (ClientId) REFERENCES Users(UserId) ON DELETE CASCADE
);


-- ============================================================================
-- 3. FREELANCERS (1:1 with Users where Role = 'Freelancer')
-- ============================================================================
CREATE TABLE Freelancers (
    FreelancerId INT PRIMARY KEY, -- Matches Users.UserId
    FullName NVARCHAR(100) NOT NULL,
    HourlyRate DECIMAL(10, 2) NOT NULL CHECK (HourlyRate > 0),
    WalletBalance DECIMAL(14, 2) NOT NULL DEFAULT 0.00 CHECK (WalletBalance >= 0),
    LifetimeEarnings DECIMAL(14, 2) NOT NULL DEFAULT 0.00 CHECK (LifetimeEarnings >= 0),
    CONSTRAINT FK_Freelancers_Users FOREIGN KEY (FreelancerId) REFERENCES Users(UserId) ON DELETE CASCADE
);


-- ============================================================================
-- 4. SKILLS (Master Catalog)
-- ============================================================================
CREATE TABLE Skills (
    SkillId INT IDENTITY(1,1) PRIMARY KEY,
    SkillName NVARCHAR(50) NOT NULL UNIQUE
);


-- ============================================================================
-- 5. FREELANCER_SKILLS (Many-to-Many Junction: Freelancers <-> Skills)
-- ============================================================================
CREATE TABLE FreelancerSkills (
    FreelancerId INT NOT NULL,
    SkillId INT NOT NULL,
    ProficiencyLevel TINYINT NOT NULL CHECK (ProficiencyLevel BETWEEN 1 AND 5),
    PRIMARY KEY (FreelancerId, SkillId),
    CONSTRAINT FK_FreelancerSkills_Freelancer FOREIGN KEY (FreelancerId) REFERENCES Freelancers(FreelancerId) ON DELETE CASCADE,
    CONSTRAINT FK_FreelancerSkills_Skill FOREIGN KEY (SkillId) REFERENCES Skills(SkillId) ON DELETE CASCADE
);


-- ============================================================================
-- 6. JOBS (Posted by Clients, visible to all Freelancers when Open)
-- ============================================================================
CREATE TABLE Jobs (
    JobId INT IDENTITY(1,1) PRIMARY KEY,
    ClientId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NOT NULL,
    Budget DECIMAL(12, 2) NOT NULL CHECK (Budget > 0),
    Status NVARCHAR(20) NOT NULL DEFAULT 'Open' CHECK (Status IN ('Open', 'InProgress', 'Completed', 'Cancelled')),
    PostedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Jobs_Client FOREIGN KEY (ClientId) REFERENCES Clients(ClientId)
);


-- ============================================================================
-- 7. JOB_SKILLS (Many-to-Many Junction: Jobs <-> Skills)
-- ============================================================================
CREATE TABLE JobSkills (
    JobId INT NOT NULL,
    SkillId INT NOT NULL,
    PRIMARY KEY (JobId, SkillId),
    CONSTRAINT FK_JobSkills_Job FOREIGN KEY (JobId) REFERENCES Jobs(JobId) ON DELETE CASCADE,
    CONSTRAINT FK_JobSkills_Skill FOREIGN KEY (SkillId) REFERENCES Skills(SkillId) ON DELETE CASCADE
);


-- ============================================================================
-- 8. PROPOSALS (Main Transaction Table)
--    - UQ_Proposal_Job_Freelancer enforces BR2 (max 1 proposal per freelancer/job)
-- ============================================================================
CREATE TABLE Proposals (
    ProposalId INT IDENTITY(1,1) PRIMARY KEY,
    JobId INT NOT NULL,
    FreelancerId INT NOT NULL,
    BidAmount DECIMAL(12, 2) NOT NULL CHECK (BidAmount > 0),
    CoverLetter NVARCHAR(1000) NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Pending' CHECK (Status IN ('Pending', 'Accepted', 'Rejected')),
    SubmittedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Proposal_Job_Freelancer UNIQUE (JobId, FreelancerId),
    CONSTRAINT FK_Proposals_Job FOREIGN KEY (JobId) REFERENCES Jobs(JobId),
    CONSTRAINT FK_Proposals_Freelancer FOREIGN KEY (FreelancerId) REFERENCES Freelancers(FreelancerId)
);


-- ============================================================================
-- 9. CONTRACTS (Created when a Proposal is Accepted)
--    - UNIQUE on JobId enforces BR1 (only 1 accepted proposal/contract per job)
-- ============================================================================
CREATE TABLE Contracts (
    ContractId INT IDENTITY(1,1) PRIMARY KEY,
    JobId INT NOT NULL UNIQUE,
    ProposalId INT NOT NULL UNIQUE,
    FreelancerId INT NOT NULL,
    AgreedAmount DECIMAL(12, 2) NOT NULL CHECK (AgreedAmount > 0),
    CommissionRate DECIMAL(5, 4) NULL,   -- Stored at payout (e.g. 0.1500 = 15%)
    CommissionAmount DECIMAL(12, 2) NULL,
    NetPayout DECIMAL(12, 2) NULL,
    Status NVARCHAR(20) NOT NULL DEFAULT 'Offered' CHECK (Status IN ('Offered', 'Active', 'Completed', 'Cancelled')),
    IsPaid BIT NOT NULL DEFAULT 0,
    StartDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CompletedDate DATETIME2 NULL,
    CONSTRAINT FK_Contracts_Job FOREIGN KEY (JobId) REFERENCES Jobs(JobId),
    CONSTRAINT FK_Contracts_Proposal FOREIGN KEY (ProposalId) REFERENCES Proposals(ProposalId),
    CONSTRAINT FK_Contracts_Freelancer FOREIGN KEY (FreelancerId) REFERENCES Freelancers(FreelancerId)
);


-- ============================================================================
-- 10. REVIEWS (Post-contract client feedback)
--     - UNIQUE on ContractId enforces BR3 (only 1 review per contract)
-- ============================================================================
CREATE TABLE Reviews (
    ReviewId INT IDENTITY(1,1) PRIMARY KEY,
    ContractId INT NOT NULL UNIQUE,
    ClientId INT NOT NULL,
    FreelancerId INT NOT NULL,
    Rating TINYINT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment NVARCHAR(1000) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Reviews_Contract FOREIGN KEY (ContractId) REFERENCES Contracts(ContractId),
    CONSTRAINT FK_Reviews_Client FOREIGN KEY (ClientId) REFERENCES Clients(ClientId),
    CONSTRAINT FK_Reviews_Freelancer FOREIGN KEY (FreelancerId) REFERENCES Freelancers(FreelancerId)
);


-- ============================================================================
-- 11. NOTIFICATIONS (Payment & Contract Alerts for Users)
-- ============================================================================
CREATE TABLE Notifications (
    NotificationId INT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NOT NULL,
    Message NVARCHAR(500) NOT NULL,
    IsRead BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Notifications_User FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
);


-- ============================================================================
-- 12. SQL VIEW: Supports Report R1 (Top Freelancers by Earnings & Rating)
-- ============================================================================
CREATE VIEW vw_FreelancerPerformance AS
SELECT
    f.FreelancerId,
    f.FullName,
    u.Email,
    f.HourlyRate,
    f.WalletBalance,
    f.LifetimeEarnings,
    COUNT(DISTINCT c.ContractId) AS CompletedContracts,
    ISNULL(AVG(CAST(r.Rating AS DECIMAL(3, 2))), 0.00) AS AverageRating,
    COUNT(DISTINCT r.ReviewId) AS TotalReviews
FROM Freelancers f
INNER JOIN Users u ON f.FreelancerId = u.UserId
LEFT JOIN Contracts c ON f.FreelancerId = c.FreelancerId AND c.Status = 'Completed'
LEFT JOIN Reviews r ON f.FreelancerId = r.FreelancerId
GROUP BY f.FreelancerId, f.FullName, u.Email, f.HourlyRate, f.WalletBalance, f.LifetimeEarnings;
