namespace Task4Rps.Models;

public enum GameOutcome
{
    Win,
    Lose,
    Draw
}

public sealed record MoveValidationResult(
    bool IsValid,
    string? ErrorMessage,
    IReadOnlyList<string> NormalizedMoves);

public sealed record PendingRoundState(
    string RoundId,
    int ComputerMoveIndex,
    string ComputerMove,
    string SecretKeyHex,
    string CanonicalMessage,
    string CommitmentHex,
    IReadOnlyList<string> MovesSnapshot,
    bool IsResolved);

public sealed record StartRoundResponse(
    string RoundId,
    string Commitment,
    IReadOnlyList<string> Moves);

public sealed record PlayRoundRequest(
    string RoundId,
    int PlayerMoveIndex);

public sealed record PlayRoundResponse(
    string RoundId,
    string PlayerMove,
    string ComputerMove,
    string Outcome,
    string Commitment,
    string SecretKey,
    string CanonicalMessage,
    IReadOnlyList<string> Moves);

public sealed record VerifyHmacRequest(
    string Commitment,
    string SecretKey,
    string CanonicalMessage);

public sealed record VerifyHmacResponse(
    bool IsValid,
    string RecomputedCommitment,
    string Message);

public sealed record UpdateSettingsRequest(
    IReadOnlyList<string> Moves);
