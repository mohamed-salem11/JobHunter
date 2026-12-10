using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using JobHunter.Domain.Interfaces;
using JobHunter.Hubs;  

namespace JobHunter.Infrastructure.Repositories
{
    public class NotificationHubService : INotificationHubService
    {
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationHubService(IHubContext<NotificationHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task SendNotificationAsync(string userId, string message, int count, string url)
        {
            await _hubContext.Clients.User(userId).SendAsync("ReceiveNotification", message, count, url);
        }
    }
}