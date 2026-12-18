using FreelanceMarketplace.Dao.Interfaces;
using FreelanceMarketplace.Entity;
using FreelanceMarketplace.Exceptions;
using FreelanceMarketplace.Service.Interfaces;
using FreelanceMarketplace.Util;

namespace FreelanceMarketplace.Service.Implementations;

public class AuthServiceImpl(IUserDao userDao) : IAuthService
{
    private readonly IUserDao _userDao = userDao;

    public User Login(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new ValidationException("Email and password are required.");

        User? user = _userDao.GetUserByEmail(email.Trim());
        if (user == null || !PasswordHasher.VerifyPassword(password, user.PasswordHash))
            throw new AuthenticationException("Invalid email or password.");

        return user;
    }

    public int RegisterClient(string fullName, string email, string password, string? companyName, decimal initialDeposit)
    {
        ValidateRegistrationInputs(fullName, email, password);
        if (initialDeposit < 0m)
            throw new ValidationException("Initial wallet deposit cannot be negative.");

        if (_userDao.GetUserByEmail(email.Trim()) != null)
            throw new ValidationException($"Email '{email.Trim()}' is already registered.");

        string hash = PasswordHasher.HashPassword(password);
        User user = new(email.Trim(), hash, "Client");
        Client client = new(fullName.Trim(), companyName, initialDeposit);

        return _userDao.RegisterClient(user, client);
    }

    public int RegisterFreelancer(string fullName, string email, string password, decimal hourlyRate)
    {
        ValidateRegistrationInputs(fullName, email, password);
        if (hourlyRate <= 0m)
            throw new ValidationException("Hourly rate must be greater than zero.");

        if (_userDao.GetUserByEmail(email.Trim()) != null)
            throw new ValidationException($"Email '{email.Trim()}' is already registered.");

        string hash = PasswordHasher.HashPassword(password);
        User user = new(email.Trim(), hash, "Freelancer");
        Freelancer freelancer = new(fullName.Trim(), hourlyRate);

        return _userDao.RegisterFreelancer(user, freelancer);
    }

    public Client GetClientProfile(int clientId)
    {
        return _userDao.GetClientById(clientId)
            ?? throw new RecordNotFoundException($"Client profile not found for ID {clientId}.");
    }

    public Freelancer GetFreelancerProfile(int freelancerId)
    {
        return _userDao.GetFreelancerById(freelancerId)
            ?? throw new RecordNotFoundException($"Freelancer profile not found for ID {freelancerId}.");
    }

    public void TopUpClientWallet(int clientId, decimal amount)
    {
        if (amount <= 0m)
            throw new ValidationException("Top-up amount must be greater than zero.");

        _userDao.TopUpClientWallet(clientId, amount);
    }

    public List<Notification> GetUserNotifications(int userId, bool markAsRead = false)
    {
        List<Notification> list = _userDao.GetNotificationsByUserId(userId);
        if (markAsRead && list.Any(n => !n.IsRead))
        {
            _userDao.MarkAllNotificationsAsRead(userId);
        }
        return list;
    }

    private static void ValidateRegistrationInputs(string fullName, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ValidationException("Full name is required.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ValidationException("A valid email address is required.");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            throw new ValidationException("Password must be at least 6 characters long.");
    }
}