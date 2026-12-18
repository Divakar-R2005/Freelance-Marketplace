namespace FreelanceMarketplace.Entity;

public class Job
{
    private int _jobId;
    private int _clientId;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private decimal _budget;
    private string _status = "Open";
    private DateTime _postedAt;
    private string _clientName = string.Empty;
    private List<Skill> _requiredSkills = [];

    public Job()
    {
        _jobId = 0;
        _clientId = 0;
        _title = "Not specified";
        _description = "Not specified";
        _budget = 0m;
        _status = "Open";
        _postedAt = DateTime.UtcNow;
        _requiredSkills = [];
    }

    public Job(int jobId, int clientId, string title, string description, decimal budget, string status, DateTime postedAt)
    {
        JobId = jobId;
        ClientId = clientId;
        Title = title;
        Description = description;
        Budget = budget;
        Status = status;
        PostedAt = postedAt;
    }

    // Used when posting a new job
    public Job(int clientId, string title, string description, decimal budget)
    {
        _jobId = 0;
        ClientId = clientId;
        Title = title;
        Description = description;
        Budget = budget;
        _status = "Open";
        _postedAt = DateTime.UtcNow;
    }

    public int JobId
    {
        get => _jobId;
        set => _jobId = value >= 0
            ? value
            : throw new ArgumentException("Job ID cannot be negative.");
    }

    public int ClientId
    {
        get => _clientId;
        set => _clientId = value > 0
            ? value
            : throw new ArgumentException("Client ID must be positive.");
    }

    public string Title
    {
        get => _title;
        set => _title = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Job title cannot be empty.");
    }

    public string Description
    {
        get => _description;
        set => _description = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Job description cannot be empty.");
    }

    public decimal Budget
    {
        get => _budget;
        set => _budget = value > 0m
            ? value
            : throw new ArgumentException("Job budget must be greater than zero.");
    }

    public string Status
    {
        get => _status;
        set => _status = (value == "Open" || value == "InProgress" || value == "Completed" || value == "Cancelled")
            ? value
            : throw new ArgumentException("Invalid job status.");
    }

    public DateTime PostedAt
    {
        get => _postedAt;
        set => _postedAt = value;
    }

    public string ClientName
    {
        get => _clientName;
        set => _clientName = value ?? string.Empty;
    }

    public List<Skill> RequiredSkills
    {
        get => _requiredSkills;
        set => _requiredSkills = value ?? [];
    }
}