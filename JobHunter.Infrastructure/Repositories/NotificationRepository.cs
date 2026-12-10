using JobHunter.Infrastructure.Data;
using JobHunter.Domain.Interfaces;
using JobHunter.Domain.Entities;

namespace JobHunter.Infrastructure.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly JobHunterContext _context;

        public NotificationRepository(JobHunterContext context)
        {
            _context = context;
        }

        public async Task AddRangeAsync(IEnumerable<Notification> notifications)
        {
            await _context.Notifications.AddRangeAsync(notifications);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}