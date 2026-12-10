using Microsoft.AspNetCore.SignalR;
using Backend.Services;
using Backend.DTOs;
using System.Collections.Concurrent;

namespace Backend.Hubs;

public sealed class SessionHub : Hub
{
    private sealed record ConnectionIdentity(
        string SessionId,
        string ParticipantId,
        string ParticipantCredential);

    private static readonly ConcurrentDictionary<string, ConnectionIdentity> Connections = new();
    private readonly SessionManager sessions;

    public SessionHub(SessionManager sessions)
    {
        this.sessions = sessions;
    }

    public Task<string> Ping(string message)
    {
        return Task.FromResult($"Pong: {message}");
    }

    public async Task<bool> JoinSessionGroup(
        string sessionId,
        string participantId,
        string participantCredential)
    {
        var publicSession = sessions.MarkConnected(sessionId, participantId, participantCredential);
        if (publicSession is null)
        {
            return false;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
        Connections[Context.ConnectionId] = new ConnectionIdentity(
            sessionId,
            participantId,
            participantCredential);
        await Clients.Caller.SendAsync("SessionStateUpdated", publicSession);
        await Clients.OthersInGroup(sessionId).SendAsync("ParticipantJoined", publicSession);
        return true;
    }

    public async Task LeaveSessionGroup(
        string sessionId,
        string participantId,
        string participantCredential)
    {
        var publicSession = sessions.MarkDisconnected(sessionId, participantId, participantCredential);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
        Connections.TryRemove(Context.ConnectionId, out _);

        if (publicSession is not null)
        {
            await Clients.Group(sessionId).SendAsync("ParticipantLeft", publicSession);
        }
    }

    public async Task<ParticipantOwnDto?> SubmitVote(
        string sessionId,
        string participantId,
        string participantCredential,
        int card)
    {
        try
        {
            var ownState = sessions.SubmitVote(
                sessionId,
                participantId,
                participantCredential,
                card);
            if (ownState is null)
            {
                return null;
            }

            await Clients.Group(sessionId).SendAsync("VoteSubmitted", ownState.Session);
            await Clients.Caller.SendAsync("SessionStateUpdated", ownState.Session);
            return ownState;
        }
        catch (InvalidVoteException)
        {
            throw new HubException("Vote must be one of 1, 2, 3, 5, 8, 13 or 21.");
        }
        catch (UnauthorizedParticipantException)
        {
            throw new HubException("Invalid participant credentials.");
        }
        catch (VotingClosedException)
        {
            throw new HubException("Voting is closed.");
        }
    }

    public async Task<bool> RevealHand(string sessionId, string adminSecret)
    {
        try
        {
            var publicState = sessions.RevealHand(sessionId, adminSecret);
            if (publicState is null)
            {
                return false;
            }

            await Clients.Group(sessionId).SendAsync("HandRevealed", publicState);
            return true;
        }
        catch (UnauthorizedAdminException)
        {
            throw new HubException("Invalid administrative credentials.");
        }
    }

    public async Task<bool> StartNewHand(string sessionId, string adminSecret)
    {
        try
        {
            var publicState = sessions.StartNewHand(sessionId, adminSecret);
            if (publicState is null)
            {
                return false;
            }

            await Clients.Group(sessionId).SendAsync("NewHandStarted", publicState);
            return true;
        }
        catch (UnauthorizedAdminException)
        {
            throw new HubException("Invalid administrative credentials.");
        }
    }

    public async Task<bool> EndSession(string sessionId, string adminSecret)
    {
        if (!sessions.EndSession(sessionId, adminSecret))
        {
            throw new HubException("Invalid administrative credentials.");
        }

        await Clients.Group(sessionId).SendAsync("SessionEnded", new
        {
            sessionId,
            message = "The Poker Planning session has ended."
        });
        return true;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Connections.TryRemove(Context.ConnectionId, out var identity))
        {
            var publicSession = sessions.MarkDisconnected(
                identity.SessionId,
                identity.ParticipantId,
                identity.ParticipantCredential);
            if (publicSession is not null)
            {
                await Clients.Group(identity.SessionId).SendAsync("ParticipantLeft", publicSession);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }
}
