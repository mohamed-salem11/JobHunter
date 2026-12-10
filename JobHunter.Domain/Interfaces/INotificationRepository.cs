using JobHunter.Domain.Entities;

namespace JobHunter.Domain.Interfaces
{
    public interface INotificationRepository
    {
        Task AddRangeAsync(IEnumerable<Notification> notifications);
        Task SaveChangesAsync();
    }
}