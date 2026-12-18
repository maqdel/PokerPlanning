using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using Backend.DTOs;
using Backend.Models;

namespace Backend.Services;

public sealed class SessionManager
{
    private readonly object syncRoot = new();
    private readonly Dictionary<string, PokerSession> activeSessions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset> closedSessionCodes = new(StringComparer.Ordinal);
    private readonly TimeSpan closedCodeRetention = TimeSpan.FromHours(24);
    private readonly TimeSpan reconnectionWindow = TimeSpan.FromMinutes(5);
    private readonly TimeSpan activeSessionInactivityLimit = TimeSpan.FromHours(2);
    private static readonly HashSet<int> AllowedCards = [1, 2, 3, 5, 8, 13];

    public static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Your name is required.");
        }

        var normalized = string.Join(' ', name.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length > 50)
        {
            throw new ArgumentException("Your name must be 50 characters or fewer.");
        }

        return normalized;
    }

    public CreateSessionResponse CreateSession(string name)
    {
        var normalizedName = NormalizeName(name);

        lock (syncRoot)
        {
            var sessionId = GenerateUniqueSessionId();
            var participantId = Guid.NewGuid().ToString("N");
            var participant = new Participant
            {
                ParticipantId = participantId,
                Credential = GenerateSecret(),
                Name = normalizedName,
                IsAdmin = true,
                IsConnected = true
            };

            var session = new PokerSession
            {
                SessionId = sessionId,
                AdminId = participantId,
                AdminSecret = GenerateSecret()
            };
            session.Participants.Add(participant);
            activeSessions.Add(sessionId, session);

            return new CreateSessionResponse(
                ToPublicDto(session),
                participantId,
                participant.Credential,
                session.AdminSecret);
        }
    }

    public JoinSessionResponse JoinSession(string sessionId, string name)
    {
        if (!IsValidSessionId(sessionId))
        {
            throw new ArgumentException("Session ID must be six digits.");
        }

        var normalizedName = NormalizeName(name);

        lock (syncRoot)
        {
            if (!activeSessions.TryGetValue(sessionId, out var session))
            {
                PurgeClosedCodes(DateTimeOffset.UtcNow);
                if (closedSessionCodes.ContainsKey(sessionId))
                {
                    throw new SessionAlreadyEndedException();
                }

                throw new SessionNotFoundException();
            }

            if (session.Status != SessionStatus.Active)
            {
                throw new SessionAlreadyEndedException();
            }

            if (session.Participants.Any(participant =>
                    string.Equals(participant.Name, normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DuplicateParticipantNameException();
            }

            var participantId = Guid.NewGuid().ToString("N");
            var participant = new Participant
            {
                ParticipantId = participantId,
                Credential = GenerateSecret(),
                Name = normalizedName,
                IsAdmin = false,
                IsConnected = true
            };
            session.Participants.Add(participant);
            session.LastActivityAt = DateTimeOffset.UtcNow;

            return new JoinSessionResponse(
                ToPublicDto(session),
                participantId,
                participant.Credential);
        }
    }

    public SessionPublicDto GetPublicSession(string sessionId)
    {
        lock (syncRoot)
        {
            if (!activeSessions.TryGetValue(sessionId, out var session))
            {
                throw new SessionNotFoundException();
            }
            return ToPublicDto(session);
        }
    }

    public bool TryGetParticipant(
        string sessionId,
        string participantId,
        string participantCredential,
        out Participant participant)
    {
        lock (syncRoot)
        {
            participant = null!;
            return TryGetParticipantUnlocked(
                sessionId,
                participantId,
                participantCredential,
                out _,
                out participant);
        }
    }

    public SessionPublicDto? MarkConnected(
        string sessionId,
        string participantId,
        string participantCredential)
    {
        lock (syncRoot)
        {
            if (!TryGetParticipantUnlocked(sessionId, participantId, participantCredential, out var session, out var participant))
            {
                return null;
            }

            participant.IsConnected = true;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            return ToPublicDto(session);
        }
    }

    public SessionPublicDto? MarkDisconnected(
        string sessionId,
        string participantId,
        string participantCredential)
    {
        lock (syncRoot)
        {
            if (!TryGetParticipantUnlocked(sessionId, participantId, participantCredential, out var session, out var participant))
            {
                return null;
            }

            participant.IsConnected = false;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            return ToPublicDto(session);
        }
    }

    public TimeSpan ReconnectionWindow => reconnectionWindow;

    public ParticipantOwnDto? SubmitVote(
        string sessionId,
        string participantId,
        string participantCredential,
        int card)
    {
        lock (syncRoot)
        {
            if (!AllowedCards.Contains(card))
            {
                throw new InvalidVoteException();
            }

            if (!TryGetParticipantUnlocked(
                    sessionId,
                    participantId,
                    participantCredential,
                    out var session,
                    out var participant))
            {
                throw new UnauthorizedParticipantException();
            }

            if (session.Status != SessionStatus.Active ||
                session.RoundStatus != RoundStatus.Voting)
            {
                throw new VotingClosedException();
            }

            participant.SelectedCard = card;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            return new ParticipantOwnDto(
                participant.ParticipantId,
                participant.Name,
                participant.IsAdmin,
                participant.SelectedCard,
                ToPublicDto(session));
        }
    }

    public SessionPublicDto? RevealHand(
        string sessionId,
        string adminSecret)
    {
        lock (syncRoot)
        {
            if (!activeSessions.TryGetValue(sessionId, out var session))
            {
                return null;
            }

            if (!IsValidAdminSecret(session, adminSecret))
            {
                throw new UnauthorizedAdminException();
            }

            if (session.Status != SessionStatus.Active)
            {
                throw new SessionAlreadyEndedException();
            }

            session.RoundStatus = RoundStatus.Revealed;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            return ToPublicDto(session);
        }
    }

    public SessionPublicDto? StartNewHand(
        string sessionId,
        string adminSecret)
    {
        lock (syncRoot)
        {
            if (!activeSessions.TryGetValue(sessionId, out var session))
            {
                return null;
            }

            if (!IsValidAdminSecret(session, adminSecret))
            {
                throw new UnauthorizedAdminException();
            }

            if (session.Status != SessionStatus.Active)
            {
                throw new SessionAlreadyEndedException();
            }

            foreach (var participant in session.Participants)
            {
                participant.SelectedCard = null;
            }

            session.RoundStatus = RoundStatus.Voting;
            session.RoundNumber++;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            return ToPublicDto(session);
        }
    }

    public bool EndSession(string sessionId, string adminSecret)
    {
        lock (syncRoot)
        {
            if (!activeSessions.TryGetValue(sessionId, out var session))
            {
                return false;
            }

            var expectedAdminSecret = Encoding.UTF8.GetBytes(session.AdminSecret);
            var suppliedAdminSecret = Encoding.UTF8.GetBytes(adminSecret);
            if (expectedAdminSecret.Length != suppliedAdminSecret.Length ||
                !CryptographicOperations.FixedTimeEquals(expectedAdminSecret, suppliedAdminSecret))
            {
                return false;
            }

            session.Status = SessionStatus.Ended;
            session.LastActivityAt = DateTimeOffset.UtcNow;
            activeSessions.Remove(sessionId);
            closedSessionCodes[sessionId] = DateTimeOffset.UtcNow.Add(closedCodeRetention);
            return true;
        }
    }

    public IReadOnlyCollection<string> CleanupExpiredSessions(DateTimeOffset? utcNow = null)
    {
        var now = utcNow ?? DateTimeOffset.UtcNow;
        var expiredActiveIds = new List<string>();

        lock (syncRoot)
        {
            foreach (var (sessionId, session) in activeSessions)
            {
                if (now - session.LastActivityAt >= activeSessionInactivityLimit)
                {
                    session.Status = SessionStatus.Ended;
                    expiredActiveIds.Add(sessionId);
                }
            }

            foreach (var sessionId in expiredActiveIds)
            {
                activeSessions.Remove(sessionId);
                closedSessionCodes[sessionId] = now.Add(closedCodeRetention);
            }

            PurgeClosedCodes(now);
        }

        return expiredActiveIds;
    }

    private string GenerateUniqueSessionId()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            if (!activeSessions.ContainsKey(code) &&
                !closedSessionCodes.ContainsKey(code))
            {
                return code;
            }
        }

        throw new InvalidOperationException("No available six-digit session codes.");
    }

    private static string GenerateSecret()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private void PurgeClosedCodes(DateTimeOffset now)
    {
        var expired = closedSessionCodes
            .Where(entry => entry.Value <= now)
            .Select(entry => entry.Key)
            .ToArray();

        foreach (var code in expired)
        {
            closedSessionCodes.Remove(code);
        }
    }

    private static bool IsValidSessionId(string sessionId)
    {
        return sessionId.Length == 6 &&
               sessionId.All(char.IsAsciiDigit);
    }

    private bool TryGetParticipantUnlocked(
        string sessionId,
        string participantId,
        string participantCredential,
        out PokerSession session,
        out Participant participant)
    {
        session = null!;
        participant = null!;
        if (!activeSessions.TryGetValue(sessionId, out var foundSession))
        {
            return false;
        }

        var match = foundSession.Participants.FirstOrDefault(candidate =>
            candidate.ParticipantId == participantId);
        if (match is null)
        {
            return false;
        }

        var expected = Encoding.UTF8.GetBytes(match.Credential);
        var supplied = Encoding.UTF8.GetBytes(participantCredential);
        if (expected.Length != supplied.Length ||
            !CryptographicOperations.FixedTimeEquals(expected, supplied))
        {
            return false;
        }

        session = foundSession;
        participant = match;
        return true;
    }

    private static SessionPublicDto ToPublicDto(PokerSession session)
    {
        var participants = session.Participants
            .Select(participant => new ParticipantPublicDto(
                participant.ParticipantId,
                participant.Name,
                participant.IsAdmin,
                participant.IsConnected,
                participant.SelectedCard.HasValue,
                session.RoundStatus == RoundStatus.Revealed
                    ? participant.SelectedCard
                    : null))
            .ToArray();

        string? average = null;
        if (session.RoundStatus == RoundStatus.Revealed)
        {
            var votes = session.Participants
                .Select(participant => participant.SelectedCard)
                .Where(card => card.HasValue)
                .Select(card => card!.Value)
                .ToArray();
            if (votes.Length == 0)
            {
                average = "No votes yet";
            }
            else
            {
                var arithmeticAverage = votes.Average();
                var nearestCard = AllowedCards
                    .OrderBy(card => Math.Abs(card - arithmeticAverage))
                    .ThenByDescending(card => card)
                    .First();
                average = nearestCard.ToString(CultureInfo.InvariantCulture);
            }
        }

        return new SessionPublicDto(
            session.SessionId,
            session.Status.ToString(),
            session.RoundStatus.ToString(),
            session.RoundNumber,
            participants,
            average);
    }

    private static bool IsValidAdminSecret(PokerSession session, string adminSecret)
    {
        var expected = Encoding.UTF8.GetBytes(session.AdminSecret);
        var supplied = Encoding.UTF8.GetBytes(adminSecret);
        return expected.Length == supplied.Length &&
               CryptographicOperations.FixedTimeEquals(expected, supplied);
    }
}

public sealed class SessionNotFoundException : Exception;
public sealed class SessionAlreadyEndedException : Exception;
public sealed class DuplicateParticipantNameException : Exception;
public sealed class InvalidVoteException : Exception;
public sealed class UnauthorizedParticipantException : Exception;
public sealed class UnauthorizedAdminException : Exception;
public sealed class VotingClosedException : Exception;
