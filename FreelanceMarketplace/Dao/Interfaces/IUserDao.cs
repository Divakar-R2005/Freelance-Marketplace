using FreelanceMarketplace.Entity;

namespace FreelanceMarketplace.Dao.Interfaces;

public interface IUserDao
{
    User? GetUserByEmail(string email);
    User? GetUserById(int userId);
    int RegisterClient(User user, Client client);
    int RegisterFreelancer(User user, Freelancer freelancer);
    Client? GetClientById(int clientId);
    Freelancer? GetFreelancerById(int freelancerId);
    List<Client> GetAllClients();
    List<Freelancer> GetAllFreelancers();
    void TopUpClientWallet(int clientId, decimal amount);

    // Skills Management (FR1 & Admin)
    List<Skill> GetAllSkills();
    int AddSkill(string skillName);
    void AssignSkillToFreelancer(int freelancerId, int skillId, int proficiencyLevel);
    List<Skill> GetFreelancerSkills(int freelancerId);

    // Notifications
    List<Notification> GetNotificationsByUserId(int userId, bool unreadOnly = false);
    void MarkAllNotificationsAsRead(int userId);
}