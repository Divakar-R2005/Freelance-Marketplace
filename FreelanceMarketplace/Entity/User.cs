namespace FreelanceMarketplace.Entity;

public class User
{
    private int _userId;
    private string _email = string.Empty;
    private string _passwordHash = string.Empty;
    private string _role = string.Empty;
    private DateTime _createdAt;

    public User()
    {
        _userId = 0;
        _email = "not.specified@example.com";
        _passwordHash = "Not specified";
        _role = "Client";
        _createdAt = DateTime.UtcNow;
    }

    public User(int userId, string email, string passwordHash, string role, DateTime createdAt)
    {
        UserId = userId;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        CreatedAt = createdAt;
    }

    // Used when registering a new user
    public User(string email, string passwordHash, string role)
    {
        _userId = 0;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        _createdAt = DateTime.UtcNow;
    }

    public int UserId
    {
        get => _userId;
        set => _userId = value >= 0
            ? value
            : throw new ArgumentException("User ID cannot be negative.");
    }

    public string Email
    {
        get => _email;
        set => _email = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Email cannot be empty.");
    }

    public string PasswordHash
    {
        get => _passwordHash;
        set => _passwordHash = !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new ArgumentException("Password hash cannot be empty.");
    }

    public string Role
    {
        get => _role;
        set => _role = (value == "Admin" || value == "Client" || value == "Freelancer")
            ? value
            : throw new ArgumentException("Role must be Admin, Client, or Freelancer.");
    }

    public DateTime CreatedAt
    {
        get => _createdAt;
        set => _createdAt = value;
    }
}