using JobHunter.Domain.Entities;
using JobHunter.Domain.Interfaces;
using JobHunter.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace JobHunter.Infrastructure.Repositories
{
    public class UserInterestRepository : IUserInterestRepository
    {
        private readonly JobHunterContext _context;

        public UserInterestRepository(JobHunterContext context)
        {
            _context = context;
        }
        public async Task<List<IGrouping<ApplicationUser, UserInterest>>> GetAllWithUsersAsync()
        {
            var all = await _context.UserInterests
                .Include(ui => ui.User)
                .ToListAsync();

            return all.GroupBy(ui => ui.User).ToList();
        }
        public async Task<List<string>> GetInterestsByUserIdAsync(string userId)
            => await _context.UserInterests
                .Where(ui => ui.UserId == userId)
                .Select(ui => ui.Interest)
                .ToListAsync();

        public async Task AddRangeAsync(string userId, List<string> interests)
        {
            foreach (var interest in interests)
            {
                _context.UserInterests.Add(new UserInterest
                {
                    UserId = userId,
                    Interest = interest
                });
            }
            await _context.SaveChangesAsync();
        }

        public async Task ReplaceAllAsync(string userId, List<string> interests)
        {
            var existing = _context.UserInterests
                .Where(ui => ui.UserId == userId)
                .ToList();

            _context.UserInterests.RemoveRange(existing);

            foreach (var interest in interests)
            {
                _context.UserInterests.Add(new UserInterest
                {
                    UserId = userId,
                    Interest = interest
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}