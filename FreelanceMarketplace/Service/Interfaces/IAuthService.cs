using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Service.Interfaces;

public interface IAuthService
{
    User Login(string email, string password);
    int RegisterClient(string fullName, string email, string password, string? companyName, decimal initialDeposit);
    int RegisterFreelancer(string fullName, string email, string password, decimal hourlyRate);
    Client GetClientProfile(int clientId);
    Freelancer GetFreelancerProfile(int freelancerId);
    void TopUpClientWallet(int clientId, decimal amount);
    List<Notification> GetUserNotifications(int userId, bool markAsRead = false);
}