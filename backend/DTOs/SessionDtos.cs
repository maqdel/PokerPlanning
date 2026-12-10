namespace Backend.DTOs;

public sealed record CreateSessionRequest(string Name);

public sealed record JoinSessionRequest(string Name);

public sealed record ParticipantPublicDto(
    string ParticipantId,
    string Name,
    bool IsAdmin,
    bool IsConnected,
    bool HasVoted,
    int? SelectedCard = null);

public sealed record SessionPublicDto(
    string SessionId,
    string Status,
    string RoundStatus,
    int RoundNumber,
    IReadOnlyCollection<ParticipantPublicDto> Participants,
    string? Average = null);

public sealed record ParticipantOwnDto(
    string ParticipantId,
    string Name,
    bool IsAdmin,
    int? SelectedCard,
    SessionPublicDto Session);

public sealed record CreateSessionResponse(
    SessionPublicDto Session,
    string ParticipantId,
    string ParticipantCredential,
    string AdminSecret);

public sealed record JoinSessionResponse(
    SessionPublicDto Session,
    string ParticipantId,
    string ParticipantCredential);

public sealed record SessionConnectionRequest(
    string SessionId,
    string ParticipantId,
    string ParticipantCredential);
