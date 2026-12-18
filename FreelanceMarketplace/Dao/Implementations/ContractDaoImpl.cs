using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class ContractDaoImpl : IContractDao
{
    public Contract? GetContractById(int contractId)
    {
        const string sql = @"
            SELECT c.ContractId, c.JobId, c.ProposalId, c.FreelancerId, c.AgreedAmount,
                   c.CommissionRate, c.CommissionAmount, c.NetPayout, c.Status, c.IsPaid,
                   c.StartDate, c.CompletedDate, j.Title, f.FullName, j.ClientId
            FROM Contracts c
            INNER JOIN Jobs j ON c.JobId = j.JobId
            INNER JOIN Freelancers f ON c.FreelancerId = f.FreelancerId
            WHERE c.ContractId = @ContractId;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@ContractId", contractId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        return reader.Read() ? MapContract(reader) : null;
    }

    public Contract? GetContractByJobId(int jobId)
    {
        const string sql = @"
            SELECT c.ContractId, c.JobId, c.ProposalId, c.FreelancerId, c.AgreedAmount,
                   c.CommissionRate, c.CommissionAmount, c.NetPayout, c.Status, c.IsPaid,
                   c.StartDate, c.CompletedDate, j.Title, f.FullName, j.ClientId
            FROM Contracts c
            INNER JOIN Jobs j ON c.JobId = j.JobId
            INNER JOIN Freelancers f ON c.FreelancerId = f.FreelancerId
            WHERE c.JobId = @JobId;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@JobId", jobId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        return reader.Read() ? MapContract(reader) : null;
    }

    public List<Contract> GetContractsByClientId(int clientId)
    {
        const string sql = @"
            SELECT c.ContractId, c.JobId, c.ProposalId, c.FreelancerId, c.AgreedAmount,
                   c.CommissionRate, c.CommissionAmount, c.NetPayout, c.Status, c.IsPaid,
                   c.StartDate, c.CompletedDate, j.Title, f.FullName, j.ClientId
            FROM Contracts c
            INNER JOIN Jobs j ON c.JobId = j.JobId
            INNER JOIN Freelancers f ON c.FreelancerId = f.FreelancerId
            WHERE j.ClientId = @ClientId
            ORDER BY c.StartDate DESC;";

        return ExecuteContractListQuery(sql, "@ClientId", clientId);
    }

    public List<Contract> GetContractsByFreelancerId(int freelancerId)
    {
        const string sql = @"
            SELECT c.ContractId, c.JobId, c.ProposalId, c.FreelancerId, c.AgreedAmount,
                   c.CommissionRate, c.CommissionAmount, c.NetPayout, c.Status, c.IsPaid,
                   c.StartDate, c.CompletedDate, j.Title, f.FullName, j.ClientId
            FROM Contracts c
            INNER JOIN Jobs j ON c.JobId = j.JobId
            INNER JOIN Freelancers f ON c.FreelancerId = f.FreelancerId
            WHERE c.FreelancerId = @FreelancerId
            ORDER BY c.StartDate DESC;";

        return ExecuteContractListQuery(sql, "@FreelancerId", freelancerId);
    }

    public void UpdateContractStatus(int contractId, string newStatus)
    {
        const string sql = "UPDATE Contracts SET Status = @Status WHERE ContractId = @ContractId;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@Status", newStatus);
        cmd.Parameters.AddWithValue("@ContractId", contractId);

        conn.Open();
        int rows = cmd.ExecuteNonQuery();
        if (rows == 0)
            throw new RecordNotFoundException($"Contract with ID {contractId} was not found.");
    }

    /// <summary>
    /// Atomic payment and completion transaction (FR4 / BR4):
    /// 1. Locks and deducts AgreedAmount from Client.WalletBalance.
    /// 2. Updates Contract to Completed & IsPaid = 1 with CommissionRate, CommissionAmount, NetPayout.
    /// 3. Updates Job status to Completed.
    /// 4. Credits NetPayout to Freelancer.WalletBalance and Freelancer.LifetimeEarnings.
    /// 5. Inserts a Notification row for the Freelancer.
    /// </summary>
    public void CompleteAndPayContract(
        int contractId,
        int jobId,
        int clientId,
        int freelancerId,
        decimal agreedAmount,
        decimal commissionRate,
        decimal commissionAmount,
        decimal netPayout,
        string notificationMessage)
    {
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlTransaction tx = conn.BeginTransaction();

        try
        {
            // 1. Deduct from Client wallet (with UPDLOCK for multi-terminal concurrency safety)
            const string checkBalanceSql = "SELECT WalletBalance FROM Clients WITH (UPDLOCK) WHERE ClientId = @ClientId;";
            decimal currentBalance;
            using (SqlCommand cmdBal = new(checkBalanceSql, conn, tx))
            {
                cmdBal.Parameters.AddWithValue("@ClientId", clientId);
                object? res = cmdBal.ExecuteScalar() ?? throw new RecordNotFoundException($"Client ID {clientId} not found.");
                currentBalance = (decimal)res;
            }

            if (currentBalance < agreedAmount)
            {
                throw new InsufficientFundsException(
                    $"Insufficient wallet balance (${currentBalance:N2}) to pay contract amount (${agreedAmount:N2}).");
            }

            const string deductClientSql = @"
                UPDATE Clients
                SET WalletBalance = WalletBalance - @AgreedAmount
                WHERE ClientId = @ClientId;";
            using (SqlCommand cmdDeduct = new(deductClientSql, conn, tx))
            {
                cmdDeduct.Parameters.AddWithValue("@AgreedAmount", agreedAmount);
                cmdDeduct.Parameters.AddWithValue("@ClientId", clientId);
                cmdDeduct.ExecuteNonQuery();
            }

            // 2. Complete & settle Contract
            const string updateContractSql = @"
                UPDATE Contracts
                SET Status = 'Completed',
                    IsPaid = 1,
                    CommissionRate = @CommissionRate,
                    CommissionAmount = @CommissionAmount,
                    NetPayout = @NetPayout,
                    CompletedDate = SYSDATETIME()
                WHERE ContractId = @ContractId;";
            using (SqlCommand cmdContract = new(updateContractSql, conn, tx))
            {
                cmdContract.Parameters.AddWithValue("@CommissionRate", commissionRate);
                cmdContract.Parameters.AddWithValue("@CommissionAmount", commissionAmount);
                cmdContract.Parameters.AddWithValue("@NetPayout", netPayout);
                cmdContract.Parameters.AddWithValue("@ContractId", contractId);
                cmdContract.ExecuteNonQuery();
            }

            // 3. Mark Job Completed
            const string updateJobSql = "UPDATE Jobs SET Status = 'Completed' WHERE JobId = @JobId;";
            using (SqlCommand cmdJob = new(updateJobSql, conn, tx))
            {
                cmdJob.Parameters.AddWithValue("@JobId", jobId);
                cmdJob.ExecuteNonQuery();
            }

            // 4. Credit Freelancer WalletBalance & LifetimeEarnings
            const string creditFreelancerSql = @"
                UPDATE Freelancers
                SET WalletBalance = WalletBalance + @NetPayout,
                    LifetimeEarnings = LifetimeEarnings + @NetPayout
                WHERE FreelancerId = @FreelancerId;";
            using (SqlCommand cmdFreelancer = new(creditFreelancerSql, conn, tx))
            {
                cmdFreelancer.Parameters.AddWithValue("@NetPayout", netPayout);
                cmdFreelancer.Parameters.AddWithValue("@FreelancerId", freelancerId);
                cmdFreelancer.ExecuteNonQuery();
            }

            // 5. Notify Freelancer
            const string notifySql = @"
                INSERT INTO Notifications (UserId, Message, IsRead)
                VALUES (@UserId, @Message, 0);";
            using (SqlCommand cmdNotify = new(notifySql, conn, tx))
            {
                cmdNotify.Parameters.AddWithValue("@UserId", freelancerId);
                cmdNotify.Parameters.AddWithValue("@Message", notificationMessage);
                cmdNotify.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    private static List<Contract> ExecuteContractListQuery(string sql, string paramName, int id)
    {
        List<Contract> contracts = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue(paramName, id);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            contracts.Add(MapContract(reader));
        }
        return contracts;
    }

    private static Contract MapContract(SqlDataReader reader)
    {
        Contract c = new(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetInt32(2),
            reader.GetInt32(3),
            reader.GetDecimal(4),
            reader.GetString(8),
            reader.GetBoolean(9),
            reader.GetDateTime(10)
        );
        c.CommissionRate = reader.IsDBNull(5) ? null : reader.GetDecimal(5);
        c.CommissionAmount = reader.IsDBNull(6) ? null : reader.GetDecimal(6);
        c.NetPayout = reader.IsDBNull(7) ? null : reader.GetDecimal(7);
        c.CompletedDate = reader.IsDBNull(11) ? null : reader.GetDateTime(11);
        c.JobTitle = reader.GetString(12);
        c.FreelancerName = reader.GetString(13);
        c.ClientId = reader.GetInt32(14);
        return c;
    }
}