using System.Collections.Concurrent;
using System.Text.Json;
using Task4Rps.Models;

namespace Task4Rps.Services;

/// <summary>
/// Manages per-browser-session move configuration and pending round state using ASP.NET Core ISession.
/// Ensures each browser session is isolated and a round can only be resolved once.
/// </summary>
public sealed class GameSessionService
{
    private const string MovesSessionKey = "rps:moves";
    private const string RoundSessionKey = "rps:round";

    private static readonly ConcurrentDictionary<string, object> SessionLocks = new();

    private readonly GameRulesService _rules;
    private readonly HmacCommitmentService _hmac;

    public GameSessionService(GameRulesService rules, HmacCommitmentService hmac)
    {
        _rules = rules;
        _hmac = hmac;
    }

    public IReadOnlyList<string> GetMoves(ISession session)
    {
        string? json = session.GetString(MovesSessionKey);
        if (string.IsNullOrEmpty(json))
        {
            return GameRulesService.DefaultMoves;
        }

        try
        {
            var moves = JsonSerializer.Deserialize<List<string>>(json);
            var validation = _rules.ValidateMoves(moves);
            return validation.IsValid ? validation.NormalizedMoves : GameRulesService.DefaultMoves;
        }
        catch (JsonException)
        {
            return GameRulesService.DefaultMoves;
        }
    }

    public MoveValidationResult UpdateMoves(ISession session, IReadOnlyList<string>? moves)
    {
        var validation = _rules.ValidateMoves(moves);
        if (!validation.IsValid)
        {
            return validation;
        }

        object sessionLock = SessionLocks.GetOrAdd(session.Id, _ => new object());
        lock (sessionLock)
        {
            session.SetString(MovesSessionKey, JsonSerializer.Serialize(validation.NormalizedMoves));
            // Clear any unresolved round so the next round uses the updated move configuration
            session.Remove(RoundSessionKey);
        }

        return validation;
    }

    public StartRoundResponse StartRound(ISession session)
    {
        object sessionLock = SessionLocks.GetOrAdd(session.Id, _ => new object());
        lock (sessionLock)
        {
            IReadOnlyList<string> moves = GetMoves(session);
            PendingRoundState round = _hmac.CreateRound(moves);
            session.SetString(RoundSessionKey, JsonSerializer.Serialize(round));

            // Never expose ComputerMove, SecretKeyHex, or CanonicalMessage before the player chooses!
            return new StartRoundResponse(round.RoundId, round.CommitmentHex, round.MovesSnapshot);
        }
    }

    public (int StatusCode, PlayRoundResponse? Response, string? Error) PlayRound(
        ISession session,
        PlayRoundRequest request)
    {
        object sessionLock = SessionLocks.GetOrAdd(session.Id, _ => new object());
        lock (sessionLock)
        {
            string? roundJson = session.GetString(RoundSessionKey);
            if (string.IsNullOrEmpty(roundJson))
            {
                return (StatusCodes.Status400BadRequest, null, "No active round in this session. Please start a new round.");
            }

            PendingRoundState? round = JsonSerializer.Deserialize<PendingRoundState>(roundJson);
            if (round is null || !string.Equals(round.RoundId, request.RoundId, StringComparison.Ordinal))
            {
                return (StatusCodes.Status400BadRequest, null, "Round ID is invalid or expired for this session.");
            }

            if (round.IsResolved)
            {
                return (StatusCodes.Status409Conflict, null, "This round has already been resolved. Start a new round.");
            }

            if (request.PlayerMoveIndex < 0 || request.PlayerMoveIndex >= round.MovesSnapshot.Count)
            {
                return (StatusCodes.Status400BadRequest, null, "Selected move index is out of range.");
            }

            // Mark round as resolved immediately so it cannot be replayed or manipulated
            PendingRoundState resolved = round with { IsResolved = true };
            session.SetString(RoundSessionKey, JsonSerializer.Serialize(resolved));

            GameOutcome outcome = _rules.DetermineOutcome(
                round.MovesSnapshot,
                request.PlayerMoveIndex,
                round.ComputerMoveIndex);

            var response = new PlayRoundResponse(
                RoundId: round.RoundId,
                PlayerMove: round.MovesSnapshot[request.PlayerMoveIndex],
                ComputerMove: round.ComputerMove,
                Outcome: outcome.ToString(),
                Commitment: round.CommitmentHex,
                SecretKey: round.SecretKeyHex,
                CanonicalMessage: round.CanonicalMessage,
                Moves: round.MovesSnapshot);

            return (StatusCodes.Status200OK, response, null);
        }
    }
}
