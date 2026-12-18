using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class ProposalDaoImpl : IProposalDao
{
    public int SubmitProposal(Proposal proposal)
    {
        const string sql = @"
            INSERT INTO Proposals (JobId, FreelancerId, BidAmount, CoverLetter, Status)
            OUTPUT INSERTED.ProposalId
            VALUES (@JobId, @FreelancerId, @BidAmount, @CoverLetter, 'Pending');";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@JobId", proposal.JobId);
        cmd.Parameters.AddWithValue("@FreelancerId", proposal.FreelancerId);
        cmd.Parameters.AddWithValue("@BidAmount", proposal.BidAmount);
        cmd.Parameters.AddWithValue("@CoverLetter", (object?)proposal.CoverLetter ?? DBNull.Value);

        conn.Open();
        try
        {
            return (int)cmd.ExecuteScalar()!;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new DuplicateProposalException("You have already submitted a proposal for this job (BR2).");
        }
    }

    public Proposal? GetProposalById(int proposalId)
    {
        const string sql = @"
            SELECT p.ProposalId, p.JobId, p.FreelancerId, p.BidAmount, p.CoverLetter, p.Status, p.SubmittedAt,
                   f.FullName, f.HourlyRate
            FROM Proposals p
            INNER JOIN Freelancers f ON p.FreelancerId = f.FreelancerId
            WHERE p.ProposalId = @ProposalId;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@ProposalId", proposalId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            Proposal p = new(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5),
                reader.GetDateTime(6)
            );
            p.FreelancerName = reader.GetString(7);
            p.FreelancerHourlyRate = reader.GetDecimal(8);
            return p;
        }
        return null;
    }

    public bool HasFreelancerApplied(int jobId, int freelancerId)
    {
        const string sql = "SELECT COUNT(1) FROM Proposals WHERE JobId = @JobId AND FreelancerId = @FreelancerId;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@JobId", jobId);
        cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);

        conn.Open();
        return (int)cmd.ExecuteScalar()! > 0;
    }

    public List<Proposal> GetProposalsByJobId(int jobId)
    {
        // Fetches each applied freelancer's skills using STRING_AGG so the client sees every applicant's skills
        const string sql = @"
            SELECT p.ProposalId, p.JobId, p.FreelancerId, p.BidAmount, p.CoverLetter, p.Status, p.SubmittedAt,
                   f.FullName, f.HourlyRate,
                   ISNULL(STRING_AGG(s.SkillName, ', '), '') AS SkillList
            FROM Proposals p
            INNER JOIN Freelancers f ON p.FreelancerId = f.FreelancerId
            LEFT JOIN FreelancerSkills fs ON f.FreelancerId = fs.FreelancerId
            LEFT JOIN Skills s ON fs.SkillId = s.SkillId
            WHERE p.JobId = @JobId
            GROUP BY p.ProposalId, p.JobId, p.FreelancerId, p.BidAmount, p.CoverLetter, p.Status, p.SubmittedAt,
                     f.FullName, f.HourlyRate
            ORDER BY p.SubmittedAt ASC;";

        List<Proposal> proposals = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@JobId", jobId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            Proposal p = new(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5),
                reader.GetDateTime(6)
            );
            p.FreelancerName = reader.GetString(7);
            p.FreelancerHourlyRate = reader.GetDecimal(8);

            string rawSkills = reader.GetString(9);
            if (!string.IsNullOrWhiteSpace(rawSkills))
            {
                p.FreelancerSkills = rawSkills.Split(", ", StringSplitOptions.RemoveEmptyEntries).ToList();
            }

            proposals.Add(p);
        }
        return proposals;
    }

    public List<Proposal> GetProposalsByFreelancerId(int freelancerId)
    {
        const string sql = @"
            SELECT p.ProposalId, p.JobId, p.FreelancerId, p.BidAmount, p.CoverLetter, p.Status, p.SubmittedAt,
                   f.FullName, f.HourlyRate
            FROM Proposals p
            INNER JOIN Freelancers f ON p.FreelancerId = f.FreelancerId
            WHERE p.FreelancerId = @FreelancerId
            ORDER BY p.SubmittedAt DESC;";

        List<Proposal> list = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            Proposal p = new(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5),
                reader.GetDateTime(6)
            )
            {
                FreelancerName = reader.GetString(7),
                FreelancerHourlyRate = reader.GetDecimal(8)
            };
            list.Add(p);
        }
        return list;
    }

    /// <summary>
    /// Atomic multi-table transaction (FR4 / BR1):
    /// 1. Marks chosen proposal as Accepted.
    /// 2. Rejects all other proposals for the same job.
    /// 3. Moves Job status to InProgress.
    /// 4. Creates the Active Contract.
    /// </summary>
    public int AcceptProposalAndCreateContract(int proposalId, int jobId, int freelancerId, decimal agreedAmount)
    {
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlTransaction tx = conn.BeginTransaction();

        try
        {
            const string acceptSql = "UPDATE Proposals SET Status = 'Accepted' WHERE ProposalId = @ProposalId;";
            using (SqlCommand cmdAccept = new(acceptSql, conn, tx))
            {
                cmdAccept.Parameters.AddWithValue("@ProposalId", proposalId);
                cmdAccept.ExecuteNonQuery();
            }

            const string rejectOthersSql = @"
                UPDATE Proposals
                SET Status = 'Rejected'
                WHERE JobId = @JobId AND ProposalId <> @ProposalId;";
            using (SqlCommand cmdReject = new(rejectOthersSql, conn, tx))
            {
                cmdReject.Parameters.AddWithValue("@JobId", jobId);
                cmdReject.Parameters.AddWithValue("@ProposalId", proposalId);
                cmdReject.ExecuteNonQuery();
            }

            const string updateJobSql = "UPDATE Jobs SET Status = 'InProgress' WHERE JobId = @JobId;";
            using (SqlCommand cmdJob = new(updateJobSql, conn, tx))
            {
                cmdJob.Parameters.AddWithValue("@JobId", jobId);
                cmdJob.ExecuteNonQuery();
            }

            const string insertContractSql = @"
                INSERT INTO Contracts (JobId, ProposalId, FreelancerId, AgreedAmount, Status, IsPaid)
                OUTPUT INSERTED.ContractId
                VALUES (@JobId, @ProposalId, @FreelancerId, @AgreedAmount, 'Active', 0);";

            int contractId;
            using (SqlCommand cmdContract = new(insertContractSql, conn, tx))
            {
                cmdContract.Parameters.AddWithValue("@JobId", jobId);
                cmdContract.Parameters.AddWithValue("@ProposalId", proposalId);
                cmdContract.Parameters.AddWithValue("@FreelancerId", freelancerId);
                cmdContract.Parameters.AddWithValue("@AgreedAmount", agreedAmount);
                contractId = (int)cmdContract.ExecuteScalar()!;
            }

            tx.Commit();
            return contractId;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            tx.Rollback();
            throw new ProposalAlreadyAcceptedException("A proposal has already been accepted for this job (BR1).");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}