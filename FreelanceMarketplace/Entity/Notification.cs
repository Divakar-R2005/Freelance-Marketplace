namespace FreelanceMarketplace.Entity;

public class Notification
{
    private int _notificationId;
    private int _userId;
    private string _message = string.Empty;
    private bool _isRead;
    private DateTime _createdAt;

    public Notification()
    {
        _notificationId = 0;
        _userId = 0;
        _message = "Not specified";
        _isRead = false;
        _createdAt = DateTime.UtcNow;
    }

    public Notification(int notificationId, int userId, string message, bool isRead, DateTime createdAt)
    {
        NotificationId = notificationId;
        UserId = userId;
        Message = message;
        IsRead = isRead;
        CreatedAt = createdAt;
    }

    // Used when creating a new notification
    public Notification(int userId, string message)
    {
        _notificationId = 0;
        UserId = userId;
        Message = message;
        _isRead = false;
        _createdAt = DateTime.UtcNow;
    }

    public int NotificationId
    {
        get => _notificationId;
        set => _notificationId = value >= 0
            ? value
            : throw new ArgumentException("Notification ID cannot be negative.");
    }

    public int UserId
    {
        get => _userId;
        set => _userId = value > 0
            ? value
            : throw new ArgumentException("User ID must be positive.");
    }

    public string Message
    {
        get => _message;
        set => _message = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Notification message cannot be empty.");
    }

    public bool IsRead
    {
        get => _isRead;
        set => _isRead = value;
    }

    public DateTime CreatedAt
    {
        get => _createdAt;
        set => _createdAt = value;
    }
}