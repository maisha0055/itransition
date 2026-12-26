using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Task4Rps.Models;

namespace Task4Rps.Services;

/// <summary>
/// Handles cryptographically secure secret generation, canonical message construction,
/// HMAC-SHA256 commitment creation, and constant-time verification.
/// </summary>
public sealed class HmacCommitmentService
{
    private const int SecretKeyByteLength = 32; // 256-bit key

    /// <summary>
    /// Creates a new round with a cryptographically random computer move, a 256-bit secret key,
    /// a canonical message, and an HMAC-SHA256 commitment.
    /// </summary>
    public PendingRoundState CreateRound(IReadOnlyList<string> moves)
    {
        if (moves.Count < 3 || moves.Count % 2 == 0)
        {
            throw new ArgumentException("Moves count must be an odd number >= 3.", nameof(moves));
        }

        string roundId = Guid.NewGuid().ToString("N");
        int computerIndex = RandomNumberGenerator.GetInt32(moves.Count);
        string computerMove = moves[computerIndex];

        byte[] secretKeyBytes = RandomNumberGenerator.GetBytes(SecretKeyByteLength);
        string secretKeyHex = Convert.ToHexString(secretKeyBytes).ToLowerInvariant();

        string canonicalMessage = BuildCanonicalMessage(roundId, computerMove, moves);
        string commitmentHex = ComputeHmacHex(secretKeyBytes, canonicalMessage);

        return new PendingRoundState(
            RoundId: roundId,
            ComputerMoveIndex: computerIndex,
            ComputerMove: computerMove,
            SecretKeyHex: secretKeyHex,
            CanonicalMessage: canonicalMessage,
            CommitmentHex: commitmentHex,
            MovesSnapshot: moves.ToArray(),
            IsResolved: false);
    }

    /// <summary>
    /// Builds an unambiguous canonical message containing the round ID, computer move, and move ordering.
    /// </summary>
    public string BuildCanonicalMessage(string roundId, string computerMove, IReadOnlyList<string> moves)
    {
        return JsonSerializer.Serialize(new
        {
            roundId,
            computerMove,
            moves
        });
    }

    /// <summary>
    /// Verifies an HMAC-SHA256 commitment using constant-time comparison.
    /// </summary>
    public VerifyHmacResponse VerifyCommitment(string commitmentHex, string secretKeyHex, string canonicalMessage)
    {
        if (string.IsNullOrWhiteSpace(commitmentHex) ||
            string.IsNullOrWhiteSpace(secretKeyHex) ||
            string.IsNullOrEmpty(canonicalMessage))
        {
            return new VerifyHmacResponse(false, string.Empty, "Missing commitment, secret key, or canonical message.");
        }

        byte[] providedCommitmentBytes;
        byte[] secretKeyBytes;

        try
        {
            providedCommitmentBytes = Convert.FromHexString(commitmentHex.Trim());
            secretKeyBytes = Convert.FromHexString(secretKeyHex.Trim());
        }
        catch (FormatException)
        {
            return new VerifyHmacResponse(false, string.Empty, "Invalid hexadecimal format in commitment or secret key.");
        }

        byte[] recomputedBytes = ComputeHmacBytes(secretKeyBytes, canonicalMessage);
        string recomputedHex = Convert.ToHexString(recomputedBytes).ToLowerInvariant();

        bool matches = providedCommitmentBytes.Length == recomputedBytes.Length &&
                       CryptographicOperations.FixedTimeEquals(providedCommitmentBytes, recomputedBytes);

        string message = matches
            ? "Verification succeeded: HMAC-SHA256 matches the original commitment. The computer did not change its move."
            : "Verification failed: Recomputed HMAC-SHA256 does not match the original commitment.";

        return new VerifyHmacResponse(matches, recomputedHex, message);
    }

    private static string ComputeHmacHex(byte[] secretKeyBytes, string canonicalMessage)
    {
        byte[] hash = ComputeHmacBytes(secretKeyBytes, canonicalMessage);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static byte[] ComputeHmacBytes(byte[] secretKeyBytes, string canonicalMessage)
    {
        using var hmac = new HMACSHA256(secretKeyBytes);
        byte[] messageBytes = Encoding.UTF8.GetBytes(canonicalMessage);
        return hmac.ComputeHash(messageBytes);
    }
}
