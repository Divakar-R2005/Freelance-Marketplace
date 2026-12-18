using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class JobDaoImpl : IJobDao
{
    public int CreateJob(Job job, List<int> requiredSkillIds)
    {
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        conn.Open();
        using SqlTransaction tx = conn.BeginTransaction();

        try
        {
            const string insertJobSql = @"
                INSERT INTO Jobs (ClientId, Title, Description, Budget, Status)
                OUTPUT INSERTED.JobId
                VALUES (@ClientId, @Title, @Description, @Budget, 'Open');";

            int newJobId;
            using (SqlCommand cmdJob = new(insertJobSql, conn, tx))
            {
                cmdJob.Parameters.AddWithValue("@ClientId", job.ClientId);
                cmdJob.Parameters.AddWithValue("@Title", job.Title);
                cmdJob.Parameters.AddWithValue("@Description", job.Description);
                cmdJob.Parameters.AddWithValue("@Budget", job.Budget);
                newJobId = (int)cmdJob.ExecuteScalar()!;
            }

            const string insertSkillSql = "INSERT INTO JobSkills (JobId, SkillId) VALUES (@JobId, @SkillId);";
            foreach (int skillId in requiredSkillIds.Distinct())
            {
                using SqlCommand cmdSkill = new(insertSkillSql, conn, tx);
                cmdSkill.Parameters.AddWithValue("@JobId", newJobId);
                cmdSkill.Parameters.AddWithValue("@SkillId", skillId);
                cmdSkill.ExecuteNonQuery();
            }

            tx.Commit();
            return newJobId;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            tx.Rollback();
            throw new RecordNotFoundException("Invalid Client ID or one of the selected Skill IDs does not exist.");
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public Job? GetJobById(int jobId)
    {
        const string sql = @"
            SELECT j.JobId, j.ClientId, j.Title, j.Description, j.Budget, j.Status, j.PostedAt, c.FullName
            FROM Jobs j
            INNER JOIN Clients c ON j.ClientId = c.ClientId
            WHERE j.JobId = @JobId;";

        Job? job = null;
        using (SqlConnection conn = DbConnectionFactory.CreateNewConnection())
        using (SqlCommand cmd = new(sql, conn))
        {
            cmd.Parameters.AddWithValue("@JobId", jobId);
            conn.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                job = MapJob(reader);
            }
        }

        if (job != null)
        {
            job.RequiredSkills = GetJobRequiredSkills(job.JobId);
        }

        return job;
    }

    public List<Job> GetAllOpenJobs()
    {
        const string sql = @"
            SELECT j.JobId, j.ClientId, j.Title, j.Description, j.Budget, j.Status, j.PostedAt, c.FullName
            FROM Jobs j
            INNER JOIN Clients c ON j.ClientId = c.ClientId
            WHERE j.Status = 'Open'
            ORDER BY j.PostedAt DESC;";

        List<Job> jobs = ExecuteJobListQuery(sql, null);
        foreach (Job job in jobs)
        {
            job.RequiredSkills = GetJobRequiredSkills(job.JobId);
        }
        return jobs;
    }

    public List<Job> GetJobsByClientId(int clientId)
    {
        const string sql = @"
            SELECT j.JobId, j.ClientId, j.Title, j.Description, j.Budget, j.Status, j.PostedAt, c.FullName
            FROM Jobs j
            INNER JOIN Clients c ON j.ClientId = c.ClientId
            WHERE j.ClientId = @ClientId
            ORDER BY j.PostedAt DESC;";

        List<Job> jobs = ExecuteJobListQuery(sql, cmd => cmd.Parameters.AddWithValue("@ClientId", clientId));
        foreach (Job job in jobs)
        {
            job.RequiredSkills = GetJobRequiredSkills(job.JobId);
        }
        return jobs;
    }

    public List<Job> GetAllJobs()
    {
        const string sql = @"
            SELECT j.JobId, j.ClientId, j.Title, j.Description, j.Budget, j.Status, j.PostedAt, c.FullName
            FROM Jobs j
            INNER JOIN Clients c ON j.ClientId = c.ClientId
            ORDER BY j.PostedAt DESC;";

        List<Job> jobs = ExecuteJobListQuery(sql, null);
        foreach (Job job in jobs)
        {
            job.RequiredSkills = GetJobRequiredSkills(job.JobId);
        }
        return jobs;
    }

    public List<Skill> GetJobRequiredSkills(int jobId)
    {
        const string sql = @"
            SELECT s.SkillId, s.SkillName
            FROM JobSkills js
            INNER JOIN Skills s ON js.SkillId = s.SkillId
            WHERE js.JobId = @JobId
            ORDER BY s.SkillName;";

        List<Skill> skills = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@JobId", jobId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            skills.Add(new Skill(reader.GetInt32(0), reader.GetString(1)));
        }
        return skills;
    }

    public void UpdateJobStatus(int jobId, string status)
    {
        const string sql = "UPDATE Jobs SET Status = @Status WHERE JobId = @JobId;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@JobId", jobId);

        conn.Open();
        int rows = cmd.ExecuteNonQuery();
        if (rows == 0)
            throw new RecordNotFoundException($"Job with ID {jobId} was not found.");
    }

    private static List<Job> ExecuteJobListQuery(string sql, Action<SqlCommand>? paramSetter)
    {
        List<Job> jobs = new();
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        paramSetter?.Invoke(cmd);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            jobs.Add(MapJob(reader));
        }
        return jobs;
    }

    private static Job MapJob(SqlDataReader reader)
    {
        Job job = new(
            reader.GetInt32(0),
            reader.GetInt32(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetString(5),
            reader.GetDateTime(6)
        )
        {
            ClientName = reader.GetString(7)
        };
        return job;
    }
}