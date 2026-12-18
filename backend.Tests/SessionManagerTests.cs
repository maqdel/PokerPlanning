using Backend.Services;

namespace Backend.Tests;

public class SessionManagerTests
{
    [Fact]
    public void CreateSession_ReturnsSixDigitCodeAndAdminParticipant()
    {
        var sessions = new SessionManager();

        var response = sessions.CreateSession("  Ada   Lovelace ");

        Assert.Matches(@"^[0-9]{6}$", response.Session.SessionId);
        Assert.Single(response.Session.Participants);
        Assert.True(response.Session.Participants.Single().IsAdmin);
        Assert.False(string.IsNullOrWhiteSpace(response.ParticipantCredential));
        Assert.False(string.IsNullOrWhiteSpace(response.AdminSecret));
    }

    [Fact]
    public void JoinSession_AddsParticipantAndRejectsDuplicateNameCaseInsensitively()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        var joined = sessions.JoinSession(created.Session.SessionId, " Grace ");

        Assert.Equal(2, joined.Session.Participants.Count);

        Assert.Throws<DuplicateParticipantNameException>(
            () => sessions.JoinSession(created.Session.SessionId, "aDA"));
    }

    [Fact]
    public void JoinSession_RejectsUnknownCode()
    {
        var sessions = new SessionManager();

        Assert.Throws<SessionNotFoundException>(
            () => sessions.JoinSession("999999", "Guest"));
    }

    [Fact]
    public void EndSession_RetainsClosedCodeAndRejectsDuplicateName()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.True(sessions.EndSession(created.Session.SessionId, created.AdminSecret));
        Assert.Throws<SessionAlreadyEndedException>(
            () => sessions.JoinSession(created.Session.SessionId, "Guest"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456789012345678901234567890123456789012345678901")]
    public void CreateSession_RejectsInvalidNames(string name)
    {
        var sessions = new SessionManager();

        Assert.Throws<ArgumentException>(() => sessions.CreateSession(name));
    }

    [Fact]
    public void EndSession_RejectsWrongAdminSecret()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.False(sessions.EndSession(created.Session.SessionId, "wrong-secret"));
    }

    [Fact]
    public void ParticipantConnection_CanReconnectWithValidCredentials()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var joined = sessions.JoinSession(created.Session.SessionId, "Grace");

        var disconnected = sessions.MarkDisconnected(
            joined.Session.SessionId,
            joined.ParticipantId,
            joined.ParticipantCredential);
        Assert.NotNull(disconnected);
        Assert.False(disconnected!.Participants.Single(item => item.ParticipantId == joined.ParticipantId).IsConnected);

        var reconnected = sessions.MarkConnected(
            joined.Session.SessionId,
            joined.ParticipantId,
            joined.ParticipantCredential);
        Assert.NotNull(reconnected);
        Assert.True(reconnected!.Participants.Single(item => item.ParticipantId == joined.ParticipantId).IsConnected);
    }

    [Fact]
    public void ParticipantConnection_RejectsWrongCredential()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.Null(sessions.MarkConnected(
            created.Session.SessionId,
            created.ParticipantId,
            "wrong-credential"));
    }

    [Fact]
    public void SubmitVote_StoresValueButDoesNotExposeItBeforeReveal()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var joined = sessions.JoinSession(created.Session.SessionId, "Grace");

        var ownState = sessions.SubmitVote(
            joined.Session.SessionId,
            joined.ParticipantId,
            joined.ParticipantCredential,
            8);

        Assert.Equal(8, ownState!.SelectedCard);
        var publicState = sessions.GetPublicSession(joined.Session.SessionId);
        var grace = publicState.Participants.Single(participant =>
            participant.ParticipantId == joined.ParticipantId);
        Assert.True(grace.HasVoted);
        Assert.Null(grace.SelectedCard);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(0)]
    public void SubmitVote_RejectsInvalidCards(int card)
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.Throws<InvalidVoteException>(() =>
            sessions.SubmitVote(
                created.Session.SessionId,
                created.ParticipantId,
                created.ParticipantCredential,
                card));
    }

    [Fact]
    public void RevealHand_RevealsValuesAndCalculatesAverage()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var grace = sessions.JoinSession(created.Session.SessionId, "Grace");
        var lin = sessions.JoinSession(created.Session.SessionId, "Lin");

        sessions.SubmitVote(created.Session.SessionId, created.ParticipantId, created.ParticipantCredential, 5);
        sessions.SubmitVote(grace.Session.SessionId, grace.ParticipantId, grace.ParticipantCredential, 8);
        sessions.SubmitVote(lin.Session.SessionId, lin.ParticipantId, lin.ParticipantCredential, 5);

        var revealed = sessions.RevealHand(
            created.Session.SessionId,
            created.AdminSecret);

        Assert.Equal("5", revealed!.Average);
        Assert.All(revealed.Participants, participant =>
        {
            if (participant.ParticipantId == lin.ParticipantId)
            {
                Assert.Equal(5, participant.SelectedCard);
            }
        });
        Assert.Throws<VotingClosedException>(() =>
            sessions.SubmitVote(
                created.Session.SessionId,
                created.ParticipantId,
                created.ParticipantCredential,
                13));
    }

    [Fact]
    public void RevealHand_WithNoVotesReturnsNoVotesYet()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        var revealed = sessions.RevealHand(created.Session.SessionId, created.AdminSecret);

        Assert.Equal("No votes yet", revealed!.Average);
    }

    [Fact]
    public void RevealHand_RoundsAverageToNearestAvailableCard()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var grace = sessions.JoinSession(created.Session.SessionId, "Grace");
        var lin = sessions.JoinSession(created.Session.SessionId, "Lin");
        var sam = sessions.JoinSession(created.Session.SessionId, "Sam");

        sessions.SubmitVote(created.Session.SessionId, created.ParticipantId, created.ParticipantCredential, 5);
        sessions.SubmitVote(grace.Session.SessionId, grace.ParticipantId, grace.ParticipantCredential, 8);
        sessions.SubmitVote(lin.Session.SessionId, lin.ParticipantId, lin.ParticipantCredential, 5);
        sessions.SubmitVote(sam.Session.SessionId, sam.ParticipantId, sam.ParticipantCredential, 13);

        var revealed = sessions.RevealHand(created.Session.SessionId, created.AdminSecret);

        Assert.Equal("8", revealed!.Average);
    }

    [Fact]
    public void RevealHand_RoundsTiesUpToHigherAvailableCard()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var grace = sessions.JoinSession(created.Session.SessionId, "Grace");

        sessions.SubmitVote(created.Session.SessionId, created.ParticipantId, created.ParticipantCredential, 2);
        sessions.SubmitVote(grace.Session.SessionId, grace.ParticipantId, grace.ParticipantCredential, 3);

        var revealed = sessions.RevealHand(created.Session.SessionId, created.AdminSecret);

        Assert.Equal("3", revealed!.Average);
    }

    [Fact]
    public void StartNewHand_ResetsVotesAndIncrementsRound()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        sessions.SubmitVote(
            created.Session.SessionId,
            created.ParticipantId,
            created.ParticipantCredential,
            13);
        sessions.RevealHand(created.Session.SessionId, created.AdminSecret);

        var fresh = sessions.StartNewHand(created.Session.SessionId, created.AdminSecret);

        Assert.Equal(2, fresh!.RoundNumber);
        Assert.Equal("Voting", fresh.RoundStatus);
        Assert.All(fresh.Participants, participant =>
        {
            Assert.False(participant.HasVoted);
            Assert.Null(participant.SelectedCard);
        });
    }

    [Fact]
    public void RevealAndNewHand_RejectWrongAdminSecret()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.Throws<UnauthorizedAdminException>(() =>
            sessions.RevealHand(created.Session.SessionId, "wrong"));
        Assert.Throws<UnauthorizedAdminException>(() =>
            sessions.StartNewHand(created.Session.SessionId, "wrong"));
    }

    [Fact]
    public void CleanupExpiredSessions_EndsInactiveSessionAndRetainsClosedCode()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        var now = DateTimeOffset.UtcNow.AddHours(3);

        var expired = sessions.CleanupExpiredSessions(now);

        Assert.Contains(created.Session.SessionId, expired);
        Assert.Throws<SessionAlreadyEndedException>(() =>
            sessions.JoinSession(created.Session.SessionId, "Grace"));
    }

    [Fact]
    public void CleanupExpiredSessions_PurgesClosedCodeAfterRetention()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");
        Assert.True(sessions.EndSession(created.Session.SessionId, created.AdminSecret));

        var now = DateTimeOffset.UtcNow.AddHours(25);
        sessions.CleanupExpiredSessions(now);

        Assert.Throws<SessionNotFoundException>(() =>
            sessions.JoinSession(created.Session.SessionId, "Grace"));
    }

    [Fact]
    public void SubmitVote_IsRejectedAfterSessionEnds()
    {
        var sessions = new SessionManager();
        var created = sessions.CreateSession("Ada");

        Assert.True(sessions.EndSession(created.Session.SessionId, created.AdminSecret));

        Assert.Throws<UnauthorizedParticipantException>(() =>
            sessions.SubmitVote(
                created.Session.SessionId,
                created.ParticipantId,
                created.ParticipantCredential,
                5));
    }
}
