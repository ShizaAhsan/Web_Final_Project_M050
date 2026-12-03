using Microsoft.AspNetCore.SignalR;

namespace Web_Final_Project_sem_5.Hubs
{
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var user = Context.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                if (user.IsInRole("Farmer"))
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Farmer");
                }
                if (user.IsInRole("Admin"))
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Admin");
                }
            }
            await base.OnConnectedAsync();
        }
    }
}
