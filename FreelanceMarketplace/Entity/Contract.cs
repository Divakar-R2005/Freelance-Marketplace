namespace FreelanceMarketplace.Entity;

public class Contract
{
    private int _contractId;
    private int _jobId;
    private int _proposalId;
    private int _freelancerId;
    private decimal _agreedAmount;
    private decimal? _commissionRate;
    private decimal? _commissionAmount;
    private decimal? _netPayout;
    private string _status = "Offered";
    private bool _isPaid;
    private DateTime _startDate;
    private DateTime? _completedDate;

    private string _jobTitle = string.Empty;
    private string _freelancerName = string.Empty;
    private int _clientId;

    public Contract()
    {
        _contractId = 0;
        _jobId = 0;
        _proposalId = 0;
        _freelancerId = 0;
        _agreedAmount = 0m;
        _status = "Offered";
        _isPaid = false;
        _startDate = DateTime.UtcNow;
    }

    public Contract(int contractId, int jobId, int proposalId, int freelancerId, decimal agreedAmount, string status, bool isPaid, DateTime startDate)
    {
        ContractId = contractId;
        JobId = jobId;
        ProposalId = proposalId;
        FreelancerId = freelancerId;
        AgreedAmount = agreedAmount;
        Status = status;
        IsPaid = isPaid;
        StartDate = startDate;
    }

    // Used when creating a new contract from an accepted proposal
    public Contract(int jobId, int proposalId, int freelancerId, decimal agreedAmount)
    {
        _contractId = 0;
        JobId = jobId;
        ProposalId = proposalId;
        FreelancerId = freelancerId;
        AgreedAmount = agreedAmount;
        _status = "Active";
        _isPaid = false;
        _startDate = DateTime.UtcNow;
    }

    public int ContractId
    {
        get => _contractId;
        set => _contractId = value >= 0
            ? value
            : throw new ArgumentException("Contract ID cannot be negative.");
    }

    public int JobId
    {
        get => _jobId;
        set => _jobId = value > 0
            ? value
            : throw new ArgumentException("Job ID must be positive.");
    }

    public int ProposalId
    {
        get => _proposalId;
        set => _proposalId = value > 0
            ? value
            : throw new ArgumentException("Proposal ID must be positive.");
    }

    public int FreelancerId
    {
        get => _freelancerId;
        set => _freelancerId = value > 0
            ? value
            : throw new ArgumentException("Freelancer ID must be positive.");
    }

    public decimal AgreedAmount
    {
        get => _agreedAmount;
        set => _agreedAmount = value > 0m
            ? value
            : throw new ArgumentException("Agreed amount must be greater than zero.");
    }

    public decimal? CommissionRate
    {
        get => _commissionRate;
        set => _commissionRate = (!value.HasValue || (value.Value >= 0m && value.Value <= 1m))
            ? value
            : throw new ArgumentException("Commission rate must be between 0 and 1.");
    }

    public decimal? CommissionAmount
    {
        get => _commissionAmount;
        set => _commissionAmount = (!value.HasValue || value.Value >= 0m)
            ? value
            : throw new ArgumentException("Commission amount cannot be negative.");
    }

    public decimal? NetPayout
    {
        get => _netPayout;
        set => _netPayout = (!value.HasValue || value.Value >= 0m)
            ? value
            : throw new ArgumentException("Net payout cannot be negative.");
    }

    public string Status
    {
        get => _status;
        set => _status = (value == "Offered" || value == "Active" || value == "Completed" || value == "Cancelled")
            ? value
            : throw new ArgumentException("Invalid contract status.");
    }

    public bool IsPaid
    {
        get => _isPaid;
        set => _isPaid = value;
    }

    public DateTime StartDate
    {
        get => _startDate;
        set => _startDate = value;
    }

    public DateTime? CompletedDate
    {
        get => _completedDate;
        set => _completedDate = value;
    }

    public string JobTitle
    {
        get => _jobTitle;
        set => _jobTitle = value ?? string.Empty;
    }

    public string FreelancerName
    {
        get => _freelancerName;
        set => _freelancerName = value ?? string.Empty;
    }

    public int ClientId
    {
        get => _clientId;
        set => _clientId = value >= 0 ? value : 0;
    }
}