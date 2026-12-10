using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace JobHunter.Hubs
{
    public class CustomUserIdProvider : IUserIdProvider
    {
        public string GetUserId(HubConnectionContext connection)
        {
            var userId = connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            Console.WriteLine($"SignalR UserId: {userId}");
            return userId;
        }
    }
}
