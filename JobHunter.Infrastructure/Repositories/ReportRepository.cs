using JobHunter.Infrastructure.Data;
using JobHunter.Domain.Interfaces;
using JobHunter.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JobHunter.Infrastructure.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly JobHunterContext _context;

        public ReportRepository(JobHunterContext context)
        {
            _context = context;
        }

        public async Task<List<Report>> GetAllWithDetailsAsync()
        {
            return await _context.Reports
                .Include(r => r.User)
                .Include(r => r.Job)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        public async Task<Report?> GetByIdAsync(int id)
        {
            return await _context.Reports.FindAsync(id);
        }

        public async Task AddAsync(Report report)
        {
            await _context.Reports.AddAsync(report);
        }

        public void Update(Report report)
        {
            _context.Reports.Update(report);
        }

        public async Task SaveChangesAsync()
        {
            // هنا بنخلي الـ Repository يحفظ الـ Report والـ Notifications اللي اتضافت في الـ Context مع بعض
            await _context.SaveChangesAsync();
        }
    }
}