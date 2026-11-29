using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BagTrace.Web.Hubs;

[Authorize(Roles = "Admin,Manager,Staff")]
public sealed class StaffHub : Hub
{
    public const string Path = "/hubs/staff";
}
