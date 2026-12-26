using System.Security.Cryptography;
using Task4Rps.Models;

namespace Task4Rps.Services;

/// <summary>
/// Implements generalized circular Rock-Paper-Scissors rules for any odd number of moves >= 3,
/// move configuration validation, and meaningful random move name generation.
/// </summary>
public sealed class GameRulesService
{
    public static readonly IReadOnlyList<string> DefaultMoves = new[]
    {
        "Rock",
        "Paper",
        "Scissors"
    };

    private static readonly string[] CuratedNames =
    {
        "Osiris", "Fire", "Borg", "Dragon", "Phoenix", "Thunder",
        "Wizard", "Shadow", "Titan", "Storm", "Ice", "Lightning",
        "Viper", "Nova", "Zephyr", "Obsidian", "Falcon", "Tempest",
        "Aegis", "Specter", "Vortex", "Ember", "Cyclone", "Griffin"
    };

    private static readonly string[] FallbackPrefixes =
    {
        "Astral", "Solar", "Lunar", "Crimson", "Iron", "Frost", "Radiant", "Arcane"
    };

    private static readonly string[] FallbackSuffixes =
    {
        "Blade", "Pulse", "Fang", "Core", "Shield", "Flare", "Strike", "Crest"
    };

    /// <summary>
    /// Validates that moves has an odd count >= 3, no empty names, and no case-insensitive duplicates.
    /// </summary>
    public MoveValidationResult ValidateMoves(IReadOnlyList<string>? moves)
    {
        if (moves is null || moves.Count < 3)
        {
            return new MoveValidationResult(false, "At least 3 moves are required.", Array.Empty<string>());
        }

        if (moves.Count % 2 == 0)
        {
            return new MoveValidationResult(
                false,
                $"The number of moves must be odd (currently {moves.Count}). Add or remove a move.",
                Array.Empty<string>());
        }

        var normalized = new List<string>(moves.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string raw in moves)
        {
            string trimmed = (raw ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return new MoveValidationResult(false, "Move names cannot be empty.", Array.Empty<string>());
            }

            if (!seen.Add(trimmed))
            {
                return new MoveValidationResult(
                    false,
                    $"Duplicate move name detected: \"{trimmed}\" (names are case-insensitive).",
                    Array.Empty<string>());
            }

            normalized.Add(trimmed);
        }

        return new MoveValidationResult(true, null, normalized);
    }

    /// <summary>
    /// Determines the outcome for the player using the circular rule:
    /// Each move beats the previous (N - 1) / 2 moves in circular order.
    /// </summary>
    public GameOutcome DetermineOutcome(IReadOnlyList<string> moves, int playerIndex, int computerIndex)
    {
        int n = moves.Count;
        if (n < 3 || n % 2 == 0)
        {
            throw new ArgumentException("Moves count must be an odd number >= 3.", nameof(moves));
        }

        if (playerIndex < 0 || playerIndex >= n)
        {
            throw new ArgumentOutOfRangeException(nameof(playerIndex));
        }

        if (computerIndex < 0 || computerIndex >= n)
        {
            throw new ArgumentOutOfRangeException(nameof(computerIndex));
        }

        if (playerIndex == computerIndex)
        {
            return GameOutcome.Draw;
        }

        int half = (n - 1) / 2;
        int distance = (playerIndex - computerIndex + n) % n;

        // Player beats the previous 'half' moves in circular order:
        // e.g. Rock (0) beats Scissors (2) because (0 - 2 + 3) % 3 = 1 <= 1.
        return distance <= half ? GameOutcome.Win : GameOutcome.Lose;
    }

    /// <summary>
    /// Generates a meaningful random move name not already present in existingMoves.
    /// </summary>
    public string GenerateRandomMoveName(IEnumerable<string> existingMoves)
    {
        var used = new HashSet<string>(
            existingMoves.Select(m => m.Trim()),
            StringComparer.OrdinalIgnoreCase);

        var available = CuratedNames.Where(name => !used.Contains(name)).ToList();
        if (available.Count > 0)
        {
            return available[RandomNumberGenerator.GetInt32(available.Count)];
        }

        // Meaningful fallback combinations if all curated names are already in use
        var combos = new List<string>();
        foreach (string prefix in FallbackPrefixes)
        {
            foreach (string suffix in FallbackSuffixes)
            {
                string candidate = $"{prefix} {suffix}";
                if (!used.Contains(candidate))
                {
                    combos.Add(candidate);
                }
            }
        }

        if (combos.Count > 0)
        {
            return combos[RandomNumberGenerator.GetInt32(combos.Count)];
        }

        // Final guaranteed-unique meaningful fallback
        string baseName = CuratedNames[RandomNumberGenerator.GetInt32(CuratedNames.Length)];
        int suffixNumber = 2;
        while (used.Contains($"{baseName} {suffixNumber}"))
        {
            suffixNumber++;
        }
        return $"{baseName} {suffixNumber}";
    }
}
