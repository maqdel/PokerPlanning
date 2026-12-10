namespace Backend.Models;

public enum SessionStatus
{
    Active,
    Ended
}

public enum RoundStatus
{
    Voting,
    Revealed
}

public sealed class PokerSession
{
    public required string SessionId { get; init; }
    public required string AdminId { get; init; }
    public required string AdminSecret { get; init; }
    public SessionStatus Status { get; set; } = SessionStatus.Active;
    public RoundStatus RoundStatus { get; set; } = RoundStatus.Voting;
    public int RoundNumber { get; set; } = 1;
    public List<Participant> Participants { get; } = [];
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastActivityAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Participant
{
    public required string ParticipantId { get; init; }
    public required string Credential { get; init; }
    public required string Name { get; init; }
    public bool IsAdmin { get; init; }
    public bool IsConnected { get; set; } = true;
    public int? SelectedCard { get; set; }
}
