using JobHunter.Domain.Entities;

namespace JobHunter.Domain.Interfaces
{
    public interface IUserManagementRepository
    {
        Task<List<ApplicationUser>> GetAllUsersAsync();
        Task<ApplicationUser?> GetUserByIdAsync(string userId);
    }
}