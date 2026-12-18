using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Util;
using Microsoft.Data.SqlClient;

namespace FreelanceMarketplace.Dao.Implementations;

public class ReviewDaoImpl : IReviewDao
{
    public int AddReview(Review review)
    {
        const string sql = @"
            INSERT INTO Reviews (ContractId, ClientId, FreelancerId, Rating, Comment)
            OUTPUT INSERTED.ReviewId
            VALUES (@ContractId, @ClientId, @FreelancerId, @Rating, @Comment);";

        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@ContractId", review.ContractId);
        cmd.Parameters.AddWithValue("@ClientId", review.ClientId);
        cmd.Parameters.AddWithValue("@FreelancerId", review.FreelancerId);
        cmd.Parameters.AddWithValue("@Rating", review.Rating);
        cmd.Parameters.AddWithValue("@Comment", (object?)review.Comment ?? DBNull.Value);

        conn.Open();
        try
        {
            return (int)cmd.ExecuteScalar()!;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new DuplicateReviewException("A review has already been submitted for this contract (BR3).");
        }
    }

    public bool ReviewExistsForContract(int contractId)
    {
        const string sql = "SELECT COUNT(1) FROM Reviews WHERE ContractId = @ContractId;";
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@ContractId", contractId);

        conn.Open();
        return (int)cmd.ExecuteScalar()! > 0;
    }

    public List<Review> GetReviewsByFreelancerId(int freelancerId)
    {
        const string sql = @"
            SELECT ReviewId, ContractId, ClientId, FreelancerId, Rating, Comment, CreatedAt
            FROM Reviews
            WHERE FreelancerId = @FreelancerId
            ORDER BY CreatedAt DESC;";

        List<Review> reviews = [];
        using SqlConnection conn = DbConnectionFactory.CreateNewConnection();
        using SqlCommand cmd = new(sql, conn);
        cmd.Parameters.AddWithValue("@FreelancerId", freelancerId);

        conn.Open();
        using SqlDataReader reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            reviews.Add(new Review(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetByte(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.GetDateTime(6)
            ));
        }
        return reviews;
    }
}