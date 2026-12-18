namespace FreelanceMarketplace.Entity;

public class Client
{
    private int _clientId;
    private string _fullName = string.Empty;
    private string? _companyName;
    private decimal _walletBalance;
    private string _email = string.Empty;

    public Client()
    {
        _clientId = 0;
        _fullName = "Not specified";
        _companyName = null;
        _walletBalance = 0m;
        _email = string.Empty;
    }

    public Client(int clientId, string fullName, string? companyName, decimal walletBalance, string email = "")
    {
        ClientId = clientId;
        FullName = fullName;
        CompanyName = companyName;
        WalletBalance = walletBalance;
        Email = email;
    }

    // Used when registering a new client
    public Client(string fullName, string? companyName, decimal initialBalance = 0m)
    {
        _clientId = 0;
        FullName = fullName;
        CompanyName = companyName;
        WalletBalance = initialBalance;
    }

    public int ClientId
    {
        get => _clientId;
        set => _clientId = value >= 0
            ? value
            : throw new ArgumentException("Client ID cannot be negative.");
    }

    public string FullName
    {
        get => _fullName;
        set => _fullName = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Client full name cannot be empty.");
    }

    public string? CompanyName
    {
        get => _companyName;
        set => _companyName = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public decimal WalletBalance
    {
        get => _walletBalance;
        set => _walletBalance = value >= 0m
            ? value
            : throw new ArgumentException("Wallet balance cannot be negative.");
    }

    public string Email
    {
        get => _email;
        set => _email = value ?? string.Empty;
    }
}