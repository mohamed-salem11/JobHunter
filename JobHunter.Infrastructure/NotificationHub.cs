using Microsoft.AspNetCore.SignalR;

namespace JobHunter.Hubs
{
    public class NotificationHub : Hub
    {
         public async Task SendNotification(string userId, string message, int count)
        {
            await Clients.User(userId).SendAsync("ReceiveNotification", message, count);
        }
        
        public override Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            Console.WriteLine($"User connected: {userId}");
            return base.OnConnectedAsync();
        }

    }
}
