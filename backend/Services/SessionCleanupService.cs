using Microsoft.AspNetCore.SignalR;
using Backend.Hubs;

namespace Backend.Services;

public sealed class SessionCleanupService(
    SessionManager sessions,
    IHubContext<SessionHub> hubContext) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var sessionId in sessions.CleanupExpiredSessions())
            {
                await hubContext.Clients.Group(sessionId).SendAsync(
                    "SessionEnded",
                    new
                    {
                        sessionId,
                        message = "The Poker Planning session has ended."
                    },
                    stoppingToken);
            }
        }
    }
}
