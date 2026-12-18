using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Dao.Interfaces;

public interface IReviewDao
{
    int AddReview(Review review);
    bool ReviewExistsForContract(int contractId);
    List<Review> GetReviewsByFreelancerId(int freelancerId);
}