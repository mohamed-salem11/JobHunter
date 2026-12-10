using System.Threading.Tasks;

namespace JobHunter.Domain.Interfaces
{
    public interface INotificationHubService
    {
        Task SendNotificationAsync(string userId, string message, int count, string url);
    }
}