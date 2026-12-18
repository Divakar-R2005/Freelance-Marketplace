USE FreelanceMarketplaceTestDB;

-- SHA-256("Pass@123") = b6bc7b58510319a151d168ba3d5aecb3ac0a9708d06dd930f37fbc89b6cdc697
DECLARE @DefaultHash NVARCHAR(256) = N'b6bc7b58510319a151d168ba3d5aecb3ac0a9708d06dd930f37fbc89b6cdc697';

-- 1. USERS (UserId 1 = Admin, 2-6 = Clients, 7-12 = Freelancers)
INSERT INTO Users (Email, PasswordHash, Role) VALUES
('admin@marketplace.com',   @DefaultHash, 'Admin'),      -- UserId 1
('alice@techcorp.com',      @DefaultHash, 'Client'),     -- UserId 2
('bob@finova.io',           @DefaultHash, 'Client'),     -- UserId 3
('carol@retailhub.com',     @DefaultHash, 'Client'),     -- UserId 4
('david@cloudscale.dev',    @DefaultHash, 'Client'),     -- UserId 5

('elena@healthsync.org',    @DefaultHash, 'Client'),     -- UserId 6
('arjun.dev@gmail.com',     @DefaultHash, 'Freelancer'), -- UserId 7
('priya.data@gmail.com',    @DefaultHash, 'Freelancer'), -- UserId 8
('liam.cloud@gmail.com',    @DefaultHash, 'Freelancer'), -- UserId 9
('sophia.ui@gmail.com',     @DefaultHash, 'Freelancer'), -- UserId 10
('noah.sec@gmail.com',      @DefaultHash, 'Freelancer'), -- UserId 11
('maya.fullstack@gmail.com',@DefaultHash, 'Freelancer'); -- UserId 12


-- 2. CLIENTS (5 rows, seeded with WalletBalance)
INSERT INTO Clients (ClientId, FullName, CompanyName, WalletBalance) VALUES
(2, 'Alice Mercer',   'TechCorp Solutions', 15000.00),
(3, 'Bob Vance',      'Finova Systems',     22000.00),
(4, 'Carol Danvers',  'RetailHub Inc.',      8500.00),
(5, 'David Chen',     'CloudScale Labs',    12000.00),
(6, 'Elena Rostova',  'HealthSync Org',      9500.00);


-- 3. FREELANCERS (6 rows, representing different LifetimeEarnings tiers)
-- Tier 1 (< $5,000): 15% fee | Tier 2 ($5,000 - $14,999): 10% fee | Tier 3 (>= $15,000): 5% fee
INSERT INTO Freelancers (FreelancerId, FullName, HourlyRate, WalletBalance, LifetimeEarnings) VALUES
(7,  'Arjun Mehta',    65.00,  3400.00, 16500.00), -- Tier 3 (5% commission)
(8,  'Priya Nair',     55.00,  2100.00,  7200.00), -- Tier 2 (10% commission)
(9,  'Liam O''Connor', 70.00,  1850.00,  6100.00), -- Tier 2 (10% commission)
(10, 'Sophia Patel',   45.00,   950.00,  2400.00), -- Tier 1 (15% commission)
(11, 'Noah Kim',       80.00,  4200.00, 18000.00), -- Tier 3 (5% commission)
(12, 'Maya Lin',       50.00,   600.00,  1500.00); -- Tier 1 (15% commission)


-- 4. SKILLS (8 master skills)
INSERT INTO Skills (SkillName) VALUES
('C#'),             -- 1
('T-SQL'),          -- 2
('Azure'),          -- 3
('React'),          -- 4
('Python'),         -- 5
('Cybersecurity'),  -- 6
('Docker'),         -- 7
('REST API');       -- 8


-- 5. FREELANCER_SKILLS (Junction table)
INSERT INTO FreelancerSkills (FreelancerId, SkillId, ProficiencyLevel) VALUES
(7,  1, 5), (7,  2, 5), (7,  3, 4), (7,  8, 5), -- Arjun: C#, T-SQL, Azure, REST API
(8,  2, 5), (8,  5, 5), (8,  3, 4),             -- Priya: T-SQL, Python, Azure
(9,  3, 5), (9,  7, 5), (9,  1, 4),             -- Liam: Azure, Docker, C#
(10, 4, 5), (10, 8, 4),                         -- Sophia: React, REST API
(11, 6, 5), (11, 3, 4), (11, 7, 4),             -- Noah: Cybersecurity, Azure, Docker
(12, 1, 4), (12, 4, 4), (12, 2, 3), (12, 8, 4); -- Maya: C#, React, T-SQL, REST API


-- 6. JOBS (7 jobs: 2 Completed, 1 InProgress, 4 Open)
INSERT INTO Jobs (ClientId, Title, Description, Budget, Status) VALUES
(2, 'Enterprise Inventory API',      'Build a .NET 8 REST API with SQL Server backend.',        3000.00, 'Completed'),  -- JobId 1
(3, 'Payment Gateway Security Audit','Penetration testing and Azure firewall hardening.',       4000.00, 'Completed'),  -- JobId 2
(4, 'E-Commerce Storefront UI',      'Responsive React frontend integrated with checkout API.',  2500.00, 'InProgress'), -- JobId 3
(2, 'Data Warehouse ETL Pipeline',   'Optimize T-SQL stored procedures and Python ETL jobs.',   3200.00, 'Open'),       -- JobId 4
(5, 'Kubernetes & Docker Migration', 'Containerize legacy .NET services on Azure.',             3500.00, 'Open'),       -- JobId 5
(6, 'Patient Portal Backend',        'HIPAA-compliant C# REST API with T-SQL encryption.',      4500.00, 'Open'),       -- JobId 6
(3, 'Real-Time Fraud Scoring API',   'Low-latency Python & T-SQL anomaly detection service.',   3800.00, 'Open');       -- JobId 7


-- 7. JOB_SKILLS (Junction table)
INSERT INTO JobSkills (JobId, SkillId) VALUES
(1, 1), (1, 2), (1, 8),         -- Job 1: C#, T-SQL, REST API
(2, 6), (2, 3),                 -- Job 2: Cybersecurity, Azure
(3, 4), (3, 8),                 -- Job 3: React, REST API
(4, 2), (4, 5), (4, 3),         -- Job 4: T-SQL, Python, Azure
(5, 3), (5, 7), (5, 1),         -- Job 5: Azure, Docker, C#
(6, 1), (6, 2), (6, 6), (6, 8), -- Job 6: C#, T-SQL, Cybersecurity, REST API
(7, 5), (7, 2), (7, 8);         -- Job 7: Python, T-SQL, REST API


-- 8. PROPOSALS (16 rows in main transaction table)
INSERT INTO Proposals (JobId, FreelancerId, BidAmount, CoverLetter, Status) VALUES
-- Job 1 (Completed -> Proposal 1 Accepted, 2 & 3 Rejected)
(1, 7,  2800.00, 'Experienced C# and T-SQL architect ready to deliver.', 'Accepted'), -- ProposalId 1
(1, 12, 2600.00, 'Full-stack .NET developer with REST API experience.',  'Rejected'), -- ProposalId 2
(1, 9,  2950.00, 'Can build and deploy on Azure.',                       'Rejected'), -- ProposalId 3

-- Job 2 (Completed -> Proposal 4 Accepted, 5 Rejected)
(2, 11, 3800.00, 'Certified cloud security auditor.',                    'Accepted'), -- ProposalId 4
(2, 9,  3600.00, 'Azure infrastructure and container hardening.',        'Rejected'), -- ProposalId 5

-- Job 3 (InProgress -> Proposal 6 Accepted, 7 Rejected)
(3, 10, 2400.00, 'React specialist with clean UI portfolio.',            'Accepted'), -- ProposalId 6
(3, 12, 2300.00, 'Can deliver React UI and API integration.',            'Rejected'), -- ProposalId 7

-- Job 4 (Open -> 3 Pending proposals)
(4, 8,  3000.00, '5+ years optimizing T-SQL and Python ETL pipelines.',  'Pending'),  -- ProposalId 8
(4, 7,  3150.00, 'Strong T-SQL indexing and Azure data background.',     'Pending'),  -- ProposalId 9
(4, 12, 2900.00, 'Familiar with SQL queries and data scripts.',          'Pending'),  -- ProposalId 10

-- Job 5 (Open -> 2 Pending proposals)
(5, 9,  3400.00, 'Expert in Docker, Azure, and .NET migrations.',        'Pending'),  -- ProposalId 11
(5, 11, 3500.00, 'Secure containerization on Azure.',                    'Pending'),  -- ProposalId 12

-- Job 6 (Open -> 2 Pending proposals)
(6, 7,  4300.00, 'Senior C#, T-SQL, and REST API engineer.',             'Pending'),  -- ProposalId 13
(6, 11, 4400.00, 'Security-first backend architecture.',                 'Pending'),  -- ProposalId 14

-- Job 7 (Open -> 2 Pending proposals)
(7, 8,  3600.00, 'Python & T-SQL analytics specialist.',                 'Pending'),  -- ProposalId 15
(7, 7,  3750.00, 'High-throughput API and SQL tuning.',                  'Pending');  -- ProposalId 16


-- 9. CONTRACTS (2 Completed & Paid, 1 Active)
INSERT INTO Contracts (JobId, ProposalId, FreelancerId, AgreedAmount, CommissionRate, CommissionAmount, NetPayout, Status, IsPaid, CompletedDate) VALUES
(1, 1, 7,  2800.00, 0.0500, 140.00, 2660.00, 'Completed', 1, DATEADD(DAY, -10, SYSDATETIME())), -- ContractId 1
(2, 4, 11, 3800.00, 0.0500, 190.00, 3610.00, 'Completed', 1, DATEADD(DAY, -5,  SYSDATETIME())), -- ContractId 2
(3, 6, 10, 2400.00, NULL,   NULL,   NULL,    'Active',    0, NULL);                            -- ContractId 3


-- 10. REVIEWS (2 reviews for the 2 Completed contracts)
INSERT INTO Reviews (ContractId, ClientId, FreelancerId, Rating, Comment) VALUES
(1, 2, 7,  5, 'Arjun delivered clean C# code and fast T-SQL queries ahead of schedule.'),
(2, 3, 11, 5, 'Thorough security audit with actionable Azure remediation steps.');


-- 11. NOTIFICATIONS (Historical payout alerts for completed contracts)
INSERT INTO Notifications (UserId, Message, IsRead) VALUES
(7,  'Payment received for "Enterprise Inventory API": $2,660.00 credited after $140.00 (5%) platform fee.', 1),
(11, 'Payment received for "Payment Gateway Security Audit": $3,610.00 credited after $190.00 (5%) platform fee.', 1);
