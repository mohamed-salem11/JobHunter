using JobHunter.Domain.Entities;

namespace JobHunter.Domain.Interfaces
{
    public interface IReportRepository
    {
        Task<List<Report>> GetAllWithDetailsAsync();
        Task<Report?> GetByIdAsync(int id);
        Task AddAsync(Report report);
        void Update(Report report);
         Task SaveChangesAsync();
    }
}