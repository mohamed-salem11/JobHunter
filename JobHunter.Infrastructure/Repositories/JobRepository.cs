using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;
using JobHunter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JobHunter.Infrastructure.Repositories
{
    public class JobRepository : IJobRepository
    {
        private readonly JobHunterContext _context;

        public JobRepository(JobHunterContext context)
        {
            _context = context;
        }

        public async Task<List<Job>> GetAllAsync()
        {
            return await _context.Jobs.ToListAsync();
        }

        public async Task<Job?> GetByIdAsync(int id)
        {
            return await _context.Jobs.FindAsync(id);
        }

        public async Task<List<Job>> GetByUserIdAsync(string userId)
        {
            return await _context.Jobs.Where(j => j.CreatedById == userId).ToListAsync();
        }

        public async Task AddAsync(Job job)
        {
            await _context.Jobs.AddAsync(job);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Job job)
        {
            _context.Jobs.Update(job);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var job = await GetByIdAsync(id);
            if (job != null)
            {
                _context.Jobs.Remove(job);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Jobs.AnyAsync(j => j.Id == id);
        }

        public async Task<List<JobApplication>> GetTodayApplicationsWithJobDetailsAsync()
        {
            return await _context.Applications
                .Include(a => a.Job)
                .Where(a => a.Job.CreatedById != null)
                .ToListAsync();
        }

        public async Task<List<Job>> GetJobsPostedTodayAsync()
        {
            var today = DateTime.Today;
            return await _context.Jobs
                .Where(j => j.PostedDate.Date == today)
                .ToListAsync();
        }
    }
}