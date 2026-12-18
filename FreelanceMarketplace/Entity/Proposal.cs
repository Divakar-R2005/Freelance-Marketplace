namespace FreelanceMarketplace.Entity;

public class Proposal
{
    private int _proposalId;
    private int _jobId;
    private int _freelancerId;
    private decimal _bidAmount;
    private string? _coverLetter;
    private string _status = "Pending";
    private DateTime _submittedAt;

    private string _freelancerName = string.Empty;
    private decimal _freelancerHourlyRate;
    private List<string> _freelancerSkills = new();
    private decimal _skillMatchScore;

    public Proposal()
    {
        _proposalId = 0;
        _jobId = 0;
        _freelancerId = 0;
        _bidAmount = 0m;
        _coverLetter = null;
        _status = "Pending";
        _submittedAt = DateTime.UtcNow;
    }

    public Proposal(int proposalId, int jobId, int freelancerId, decimal bidAmount, string? coverLetter, string status, DateTime submittedAt)
    {
        ProposalId = proposalId;
        JobId = jobId;
        FreelancerId = freelancerId;
        BidAmount = bidAmount;
        CoverLetter = coverLetter;
        Status = status;
        SubmittedAt = submittedAt;
    }

    // Used when submitting a new proposal
    public Proposal(int jobId, int freelancerId, decimal bidAmount, string? coverLetter)
    {
        _proposalId = 0;
        JobId = jobId;
        FreelancerId = freelancerId;
        BidAmount = bidAmount;
        CoverLetter = coverLetter;
        _status = "Pending";
        _submittedAt = DateTime.UtcNow;
    }

    public int ProposalId
    {
        get => _proposalId;
        set => _proposalId = value >= 0
            ? value
            : throw new ArgumentException("Proposal ID cannot be negative.");
    }

    public int JobId
    {
        get => _jobId;
        set => _jobId = value > 0
            ? value
            : throw new ArgumentException("Job ID must be positive.");
    }

    public int FreelancerId
    {
        get => _freelancerId;
        set => _freelancerId = value > 0
            ? value
            : throw new ArgumentException("Freelancer ID must be positive.");
    }

    public decimal BidAmount
    {
        get => _bidAmount;
        set => _bidAmount = value > 0m
            ? value
            : throw new ArgumentException("Bid amount must be greater than zero.");
    }

    public string? CoverLetter
    {
        get => _coverLetter;
        set => _coverLetter = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public string Status
    {
        get => _status;
        set => _status = (value == "Pending" || value == "Accepted" || value == "Rejected")
            ? value
            : throw new ArgumentException("Invalid proposal status.");
    }

    public DateTime SubmittedAt
    {
        get => _submittedAt;
        set => _submittedAt = value;
    }

    public string FreelancerName
    {
        get => _freelancerName;
        set => _freelancerName = value ?? string.Empty;
    }

    public decimal FreelancerHourlyRate
    {
        get => _freelancerHourlyRate;
        set => _freelancerHourlyRate = value >= 0m ? value : 0m;
    }

    public List<string> FreelancerSkills
    {
        get => _freelancerSkills;
        set => _freelancerSkills = value ?? [];
    }

    public decimal SkillMatchScore
    {
        get => _skillMatchScore;
        set => _skillMatchScore = value >= 0m ? value : 0m;
    }
}