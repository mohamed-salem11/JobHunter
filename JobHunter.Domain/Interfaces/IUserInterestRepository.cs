using JobHunter.Domain.Entities;

namespace JobHunter.Domain.Interfaces
{
    public interface IUserInterestRepository
    {
        Task<List<string>> GetInterestsByUserIdAsync(string userId);
        Task AddRangeAsync(string userId, List<string> interests);
        Task ReplaceAllAsync(string userId, List<string> interests);
        Task<List<IGrouping<ApplicationUser, UserInterest>>> GetAllWithUsersAsync();

    }
}