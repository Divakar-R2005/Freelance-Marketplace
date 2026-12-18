namespace FreelanceMarketplace.Entity;

public class Freelancer
{
    private int _freelancerId;
    private string _fullName = string.Empty;
    private decimal _hourlyRate;
    private decimal _walletBalance;
    private decimal _lifetimeEarnings;
    private string _email = string.Empty;
    private List<Skill> _skills = [];

    public Freelancer()
    {
        _freelancerId = 0;
        _fullName = "Not specified";
        _hourlyRate = 0m;
        _walletBalance = 0m;
        _lifetimeEarnings = 0m;
        _email = string.Empty;
        _skills = [];
    }

    public Freelancer(int freelancerId, string fullName, decimal hourlyRate, decimal walletBalance, decimal lifetimeEarnings, string email = "")
    {
        FreelancerId = freelancerId;
        FullName = fullName;
        HourlyRate = hourlyRate;
        WalletBalance = walletBalance;
        LifetimeEarnings = lifetimeEarnings;
        Email = email;
    }

    // Used when registering a new freelancer
    public Freelancer(string fullName, decimal hourlyRate)
    {
        _freelancerId = 0;
        FullName = fullName;
        HourlyRate = hourlyRate;
        _walletBalance = 0m;
        _lifetimeEarnings = 0m;
    }

    public int FreelancerId
    {
        get => _freelancerId;
        set => _freelancerId = value >= 0
            ? value
            : throw new ArgumentException("Freelancer ID cannot be negative.");
    }

    public string FullName
    {
        get => _fullName;
        set => _fullName = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Freelancer full name cannot be empty.");
    }

    public decimal HourlyRate
    {
        get => _hourlyRate;
        set => _hourlyRate = value > 0m
            ? value
            : throw new ArgumentException("Hourly rate must be greater than zero.");
    }

    public decimal WalletBalance
    {
        get => _walletBalance;
        set => _walletBalance = value >= 0m
            ? value
            : throw new ArgumentException("Wallet balance cannot be negative.");
    }

    public decimal LifetimeEarnings
    {
        get => _lifetimeEarnings;
        set => _lifetimeEarnings = value >= 0m
            ? value
            : throw new ArgumentException("Lifetime earnings cannot be negative.");
    }

    public string Email
    {
        get => _email;
        set => _email = value ?? string.Empty;
    }

    public List<Skill> Skills
    {
        get => _skills;
        set => _skills = value ?? [];
    }
}