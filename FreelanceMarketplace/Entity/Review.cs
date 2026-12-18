namespace FreelanceMarketplace.Entity;

public class Review
{
    private int _reviewId;
    private int _contractId;
    private int _clientId;
    private int _freelancerId;
    private int _rating;
    private string? _comment;
    private DateTime _createdAt;

    public Review()
    {
        _reviewId = 0;
        _contractId = 0;
        _clientId = 0;
        _freelancerId = 0;
        _rating = 5;
        _comment = null;
        _createdAt = DateTime.UtcNow;
    }

    public Review(int reviewId, int contractId, int clientId, int freelancerId, int rating, string? comment, DateTime createdAt)
    {
        ReviewId = reviewId;
        ContractId = contractId;
        ClientId = clientId;
        FreelancerId = freelancerId;
        Rating = rating;
        Comment = comment;
        CreatedAt = createdAt;
    }

    // Used when submitting a new review
    public Review(int contractId, int clientId, int freelancerId, int rating, string? comment)
    {
        _reviewId = 0;
        ContractId = contractId;
        ClientId = clientId;
        FreelancerId = freelancerId;
        Rating = rating;
        Comment = comment;
        _createdAt = DateTime.UtcNow;
    }

    public int ReviewId
    {
        get => _reviewId;
        set => _reviewId = value >= 0
            ? value
            : throw new ArgumentException("Review ID cannot be negative.");
    }

    public int ContractId
    {
        get => _contractId;
        set => _contractId = value > 0
            ? value
            : throw new ArgumentException("Contract ID must be positive.");
    }

    public int ClientId
    {
        get => _clientId;
        set => _clientId = value > 0
            ? value
            : throw new ArgumentException("Client ID must be positive.");
    }

    public int FreelancerId
    {
        get => _freelancerId;
        set => _freelancerId = value > 0
            ? value
            : throw new ArgumentException("Freelancer ID must be positive.");
    }

    public int Rating
    {
        get => _rating;
        set => _rating = (value >= 1 && value <= 5)
            ? value
            : throw new ArgumentException("Rating must be between 1 and 5.");
    }

    public string? Comment
    {
        get => _comment;
        set => _comment = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public DateTime CreatedAt
    {
        get => _createdAt;
        set => _createdAt = value;
    }
}