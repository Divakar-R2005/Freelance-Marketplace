using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class UserDaoImpl : IUserDao
{
    public User? GetUserByEmail(string email)
    {
        const string sql = "SELECT UserId, Email, PasswordHash, Role, CreatedAt FROM Users WHERE Email = @Email";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@Email", email.Trim());

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new User(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDateTime(4)
            );
        }
        return null;
    }

    public User? GetUserById(int userId)
    {
        const string sql = "SELECT UserId, Email, PasswordHash, Role, CreatedAt FROM Users WHERE UserId = @UserId";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new User(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDateTime(4)
            );
        }
        return null;
    }

    public int RegisterClient(User user, Client client)
    {
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlTransaction tx = conn.BeginTransaction();

        try
        {
            const string insertUserSql = @"
                INSERT INTO Users (Email, PasswordHash, Role)
                OUTPUT INSERTED.UserId
                VALUES (@Email, @PasswordHash, 'Client');";

            int newUserId;
            using (SqlCommand cmdUser = new(insertUserSql, conn, tx))
            {
                cmdUser.Parameters.AddWithValue("@Email", user.Email);
                cmdUser.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
                newUserId = (int)cmdUser.ExecuteScalar()!;
            }

            const string insertClientSql = @"
                INSERT INTO Clients (ClientId, FullName, CompanyName, WalletBalance)
                VALUES (@ClientId, @FullName, @CompanyName, @WalletBalance);";

            using (SqlCommand cmdClient = new(insertClientSql, conn, tx))
            {
                cmdClient.Parameters.AddWithValue("@ClientId", newUserId);
                cmdClient.Parameters.AddWithValue("@FullName", client.FullName);
                cmdClient.Parameters.AddWithValue("@CompanyName", (object?)client.CompanyName ?? DBNull.Value);
                cmdClient.Parameters.AddWithValue("@WalletBalance", client.WalletBalance);
                cmdClient.ExecuteNonQuery();
            }

            tx.Commit();
            return newUserId;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            tx.Rollback();
            throw new ValidationException($"An account with email '{user.Email}' already exists.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public int RegisterFreelancer(User user, Freelancer freelancer)
    {
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlTransaction tx = conn.BeginTransaction();

        try
        {
            const string insertUserSql = @"
                INSERT INTO Users (Email, PasswordHash, Role)
                OUTPUT INSERTED.UserId
                VALUES (@Email, @PasswordHash, 'Freelancer');";

            int newUserId;
            using (SqlCommand cmdUser = new(insertUserSql, conn, tx))
            {
                cmdUser.Parameters.AddWithValue("@Email", user.Email);
                cmdUser.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
                newUserId = (int)cmdUser.ExecuteScalar()!;
            }

            const string insertFreelancerSql = @"
                INSERT INTO Freelancers (FreelancerId, FullName, HourlyRate, WalletBalance, LifetimeEarnings)
                VALUES (@FreelancerId, @FullName, @HourlyRate, 0.00, 0.00);";

            using (SqlCommand cmdFl = new(insertFreelancerSql, conn, tx))
            {
                cmdFl.Parameters.AddWithValue("@FreelancerId", newUserId);
                cmdFl.Parameters.AddWithValue("@FullName", freelancer.FullName);
                cmdFl.Parameters.AddWithValue("@HourlyRate", freelancer.HourlyRate);
                cmdFl.ExecuteNonQuery();
            }

            tx.Commit();
            return newUserId;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            tx.Rollback();
            throw new ValidationException($"An account with email '{user.Email}' already exists.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public Client? GetClientById(int clientId)
    {
        const string sql = @"
            SELECT c.ClientId, c.FullName, c.CompanyName, c.WalletBalance, u.Email
            FROM Clients c
            INNER JOIN Users u ON c.ClientId = u.UserId
            WHERE c.ClientId = @ClientId;";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@ClientId", clientId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            return new Client(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetString(4)
            );
        }
        return null;
    }

    public Freelancer? GetFreelancerById(int freelancerId)
    {
        const string sql = @"
            SELECT f.FreelancerId, f.FullName, f.HourlyRate, f.WalletBalance, f.LifetimeEarnings, u.Email
            FROM Freelancers f
            INNER JOIN Users u ON f.FreelancerId = u.UserId
            WHERE f.FreelancerId = @FreelancerId;";

        Freelancer? freelancer = null;
        using (SqlConnection conn = DbConnectionFactory.CreateNewConnection())
        using (SqlCommand cmd = new(sql, conn))
        {
            cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);
            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                freelancer = new Freelancer(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetDecimal(2),
                    reader.GetDecimal(3),
                    reader.GetDecimal(4),
                    reader.GetString(5)
                );
            }
        }

        if (freelancer != null)
        {
            freelancer.Skills = GetFreelancerSkills(freelancerId);
        }

        return freelancer;
    }

    public List<Client> GetAllClients()
    {
        const string sql = @"
            SELECT c.ClientId, c.FullName, c.CompanyName, c.WalletBalance, u.Email
            FROM Clients c
            INNER JOIN Users u ON c.ClientId = u.UserId
            ORDER BY c.ClientId;";

        List<Client> clients = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            clients.Add(new Client(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.GetDecimal(3),
                reader.GetString(4)
            ));
        }
        return clients;
    }

    public List<Freelancer> GetAllFreelancers()
    {
        const string sql = @"
            SELECT f.FreelancerId, f.FullName, f.HourlyRate, f.WalletBalance, f.LifetimeEarnings, u.Email
            FROM Freelancers f
            INNER JOIN Users u ON f.FreelancerId = u.UserId
            ORDER BY f.FreelancerId;";

        List<Freelancer> list = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Freelancer(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetDecimal(2),
                reader.GetDecimal(3),
                reader.GetDecimal(4),
                reader.GetString(5)
            ));
        }
        return list;
    }

    public void TopUpClientWallet(int clientId, decimal amount)
    {
        const string sql = "UPDATE Clients SET WalletBalance = WalletBalance + @Amount WHERE ClientId = @ClientId;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@Amount", amount);
        cmd.Parameters.AddWithValue("@ClientId", clientId);

        conn.Open();
        int rows = cmd.ExecuteNonQuery();
        if (rows == 0)
            throw new RecordNotFoundException($"Client with ID {clientId} was not found.");
    }

    public List<Skill> GetAllSkills()
    {
        const string sql = "SELECT SkillId, SkillName FROM Skills ORDER BY SkillName;";
        List<Skill> skills = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            skills.Add(new Skill(reader.GetInt32(0), reader.GetString(1)));
        }
        return skills;
    }

    public int AddSkill(string skillName)
    {
        const string sql = "INSERT INTO Skills (SkillName) OUTPUT INSERTED.SkillId VALUES (@SkillName);";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@SkillName", skillName.Trim());

        conn.Open();
        try
        {
            return (int)cmd.ExecuteScalar()!;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new ValidationException($"Skill '{skillName}' already exists in the catalog.");
        }
    }

    public void AssignSkillToFreelancer(int freelancerId, int skillId, int proficiencyLevel)
    {
        const string sql = @"
            MERGE FreelancerSkills AS target
            USING (SELECT @FreelancerId AS FreelancerId, @SkillId AS SkillId) AS source
            ON (target.FreelancerId = source.FreelancerId AND target.SkillId = source.SkillId)
            WHEN MATCHED THEN
                UPDATE SET ProficiencyLevel = @ProficiencyLevel
            WHEN NOT MATCHED THEN
                INSERT (FreelancerId, SkillId, ProficiencyLevel)
                VALUES (@FreelancerId, @SkillId, @ProficiencyLevel);";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);
        cmd.Parameters.AddWithValue("@SkillId", skillId);
        cmd.Parameters.AddWithValue("@ProficiencyLevel", proficiencyLevel);

        conn.Open();
        try
        {
            cmd.ExecuteNonQuery();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new RecordNotFoundException("Freelancer ID or Skill ID does not exist.");
        }
    }

    public List<Skill> GetFreelancerSkills(int freelancerId)
    {
        const string sql = @"
            SELECT s.SkillId, s.SkillName, fs.ProficiencyLevel
            FROM FreelancerSkills fs
            INNER JOIN Skills s ON fs.SkillId = s.SkillId
            WHERE fs.FreelancerId = @FreelancerId
            ORDER BY fs.ProficiencyLevel DESC, s.SkillName;";

        List<Skill> skills = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            skills.Add(new Skill(reader.GetInt32(0), reader.GetString(1), reader.GetByte(2)));
        }
        return skills;
    }

    public List<Notification> GetNotificationsByUserId(int userId, bool unreadOnly = false)
    {
        string sql = @"
            SELECT NotificationId, UserId, Message, IsRead, CreatedAt
            FROM Notifications
            WHERE UserId = @UserId " + (unreadOnly ? "AND IsRead = 0 " : "") + @"
            ORDER BY CreatedAt DESC;";

        List<Notification> list = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Notification(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetBoolean(3),
                reader.GetDateTime(4)
            ));
        }
        return list;
    }

    public void MarkAllNotificationsAsRead(int userId)
    {
        const string sql = "UPDATE Notifications SET IsRead = 1 WHERE UserId = @UserId AND IsRead = 0;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        conn.Open();
        cmd.ExecuteNonQuery();
    }
}