using JobHunter.Domain.Entities;

namespace JobHunter.Domain.Interfaces
{
    public interface IJobRepository
    {
        Task<List<Job>> GetAllAsync();
        Task<Job?> GetByIdAsync(int id);
        Task<List<Job>> GetByUserIdAsync(string userId);
        Task AddAsync(Job job);
        Task UpdateAsync(Job job);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<List<JobApplication>> GetTodayApplicationsWithJobDetailsAsync();
        Task<List<Job>> GetJobsPostedTodayAsync();
    }
}