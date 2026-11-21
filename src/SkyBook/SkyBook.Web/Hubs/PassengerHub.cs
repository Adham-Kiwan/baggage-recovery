using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SkyBook.Web.Hubs;

/// <summary>
/// SB-13: live updates for passengers. Server → browser only: the hub has no methods the browser can call.
/// Each connection joins ONE group named after the logged-in user's id, taken from the auth cookie
/// (<see cref="HubCallerContext.UserIdentifier"/> = the NameIdentifier claim), never from anything the browser sends.
/// So a push to "user:{id}" reaches every open tab of that passenger, and nobody else.
/// SignalR removes connections from their groups automatically when they disconnect.
/// </summary>
[Authorize(Roles = "Passenger")]
public class PassengerHub : Hub
{
    public const string Path = "/hubs/passenger";

    /// <summary>Client-side event names (the JS registers handlers with these names).</summary>
    public static class Events
    {
        /// <summary>Any change to one of the passenger's reports (M4: replaces M3's reportStatusChanged).</summary>
        public const string ReportUpdated = "reportUpdated";
    }

    public static string GroupFor(string userId) => $"user:{userId}";

    public override async Task OnConnectedAsync()
    {
        // [Authorize] guarantees an authenticated user, so UserIdentifier is set.
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(Context.UserIdentifier!));
        await base.OnConnectedAsync();
    }
}
