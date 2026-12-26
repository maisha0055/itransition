using Microsoft.AspNetCore.Http;
using Task4Rps.Models;
using Task4Rps.Services;

namespace Task4Rps.Tests;

internal static class Assert
{
    public static void True(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException($"Assertion failed (expected true): {message}");
    }

    public static void False(bool condition, string message)
    {
        if (condition) throw new InvalidOperationException($"Assertion failed (expected false): {message}");
    }

    public static void Equal<T>(T expected, T actual, string message = "")
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Assertion failed: expected '{expected}', got '{actual}'. {message}");
        }
    }

    public static void SequenceEqual<T>(IReadOnlyList<T> expected, IReadOnlyList<T> actual, string message = "")
    {
        if (!expected.SequenceEqual(actual))
        {
            throw new InvalidOperationException($"Sequence mismatch. {message}");
        }
    }

    public static void NotEqual<T>(T notExpected, T actual, string message = "")
    {
        if (EqualityComparer<T>.Default.Equals(notExpected, actual))
        {
            throw new InvalidOperationException($"Assertion failed: did not expect '{notExpected}'. {message}");
        }
    }

    public static void NotNull<T>(T? value, string message = "") where T : class
    {
        if (value is null) throw new InvalidOperationException($"Expected non-null value. {message}");
    }

    public static void Null<T>(T? value, string message = "") where T : class
    {
        if (value is not null) throw new InvalidOperationException($"Expected null value. {message}");
    }
}

public static class Program
{
    public static int Main()
    {
        var tests = new (string Name, Action Run)[]
        {
            ("Default moves are Rock, Paper, Scissors", TestDefaultMoves),
            ("3-move standard Rock-Paper-Scissors rules", TestThreeMoves),
            ("5, 7, 11-move circular rules (draw & single winner per pair)", TestOddConfigurations),
            ("Reordering moves changes winning relationships", TestReorderingChangesRules),
            ("Even-number and <3 move configurations are rejected", TestInvalidCounts),
            ("Case-insensitive duplicate move names are rejected", TestDuplicatesRejected),
            ("Empty/whitespace move names are rejected", TestEmptyNamesRejected),
            ("Meaningful random move name generation", TestRandomNameGeneration),
            ("HMAC commitment generated before player move & passes verification", TestHmacValid),
            ("Modified secret key fails HMAC verification", TestHmacTamperedKey),
            ("Modified computer move fails HMAC verification", TestHmacTamperedMove),
            ("Modified commitment fails HMAC verification", TestHmacTamperedCommitment),
            ("Round cannot be resolved twice & computer move never changes", TestSingleResolution),
            ("Different browser sessions do not share pending rounds", TestSessionIsolation)
        };

        int passed = 0;
        foreach (var (name, run) in tests)
        {
            run();
            passed++;
            Console.WriteLine($"[PASS] {name}");
        }

        Console.WriteLine($"\nAll {passed}/{tests.Length} automated C# tests passed.");
        return 0;
    }

    private static void TestDefaultMoves()
    {
        Assert.SequenceEqual(new[] { "Rock", "Paper", "Scissors" }, GameRulesService.DefaultMoves);
    }

    private static void TestThreeMoves()
    {
        var rules = new GameRulesService();
        var moves = GameRulesService.DefaultMoves;

        Assert.Equal(GameOutcome.Draw, rules.DetermineOutcome(moves, 0, 0), "Rock vs Rock");
        Assert.Equal(GameOutcome.Draw, rules.DetermineOutcome(moves, 1, 1), "Paper vs Paper");
        Assert.Equal(GameOutcome.Draw, rules.DetermineOutcome(moves, 2, 2), "Scissors vs Scissors");

        Assert.Equal(GameOutcome.Win, rules.DetermineOutcome(moves, 0, 2), "Rock beats Scissors");
        Assert.Equal(GameOutcome.Win, rules.DetermineOutcome(moves, 2, 1), "Scissors beats Paper");
        Assert.Equal(GameOutcome.Win, rules.DetermineOutcome(moves, 1, 0), "Paper beats Rock");

        Assert.Equal(GameOutcome.Lose, rules.DetermineOutcome(moves, 2, 0), "Scissors loses to Rock");
        Assert.Equal(GameOutcome.Lose, rules.DetermineOutcome(moves, 1, 2), "Paper loses to Scissors");
        Assert.Equal(GameOutcome.Lose, rules.DetermineOutcome(moves, 0, 1), "Rock loses to Paper");
    }

    private static void TestOddConfigurations()
    {
        var rules = new GameRulesService();
        foreach (int count in new[] { 5, 7, 11 })
        {
            var moves = Enumerable.Range(1, count).Select(i => $"Element{i}").ToArray();
            Assert.True(rules.ValidateMoves(moves).IsValid, $"Count {count} should be valid");

            for (int i = 0; i < count; i++)
            {
                Assert.Equal(GameOutcome.Draw, rules.DetermineOutcome(moves, i, i));
                int wins = 0;
                int losses = 0;
                for (int j = 0; j < count; j++)
                {
                    if (i == j) continue;
                    var ij = rules.DetermineOutcome(moves, i, j);
                    var ji = rules.DetermineOutcome(moves, j, i);
                    Assert.NotEqual(GameOutcome.Draw, ij);
                    Assert.NotEqual(ij, ji);
                    if (ij == GameOutcome.Win) wins++;
                    else losses++;
                }
                Assert.Equal((count - 1) / 2, wins, $"Wins for N={count}");
                Assert.Equal((count - 1) / 2, losses, $"Losses for N={count}");
            }
        }
    }

    private static void TestReorderingChangesRules()
    {
        var rules = new GameRulesService();
        var original = new[] { "Rock", "Paper", "Scissors" };
        var reordered = new[] { "Rock", "Scissors", "Paper" };

        Assert.Equal(GameOutcome.Lose, rules.DetermineOutcome(original, 0, 1));
        Assert.Equal(GameOutcome.Win, rules.DetermineOutcome(reordered, 0, 2));
        Assert.Equal(GameOutcome.Lose, rules.DetermineOutcome(reordered, 0, 1));
    }

    private static void TestInvalidCounts()
    {
        var rules = new GameRulesService();
        foreach (int count in new[] { 0, 1, 2, 4, 6 })
        {
            var moves = Enumerable.Range(1, count).Select(i => $"Move{i}").ToArray();
            var res = rules.ValidateMoves(moves);
            Assert.False(res.IsValid, $"Count {count} must be rejected");
            Assert.NotNull(res.ErrorMessage);
        }
    }

    private static void TestDuplicatesRejected()
    {
        var rules = new GameRulesService();
        var res = rules.ValidateMoves(new[] { "Rock", "Paper", "rock" });
        Assert.False(res.IsValid, "Case-insensitive duplicates must be rejected");
    }

    private static void TestEmptyNamesRejected()
    {
        var rules = new GameRulesService();
        var res = rules.ValidateMoves(new[] { "Rock", "   ", "Scissors" });
        Assert.False(res.IsValid, "Whitespace move names must be rejected");
    }

    private static void TestRandomNameGeneration()
    {
        var rules = new GameRulesService();
        var existing = new List<string>(GameRulesService.DefaultMoves);
        for (int i = 0; i < 30; i++)
        {
            string name = rules.GenerateRandomMoveName(existing);
            Assert.False(string.IsNullOrWhiteSpace(name), "Generated name must not be empty");
            Assert.False(name.Contains("undefined", StringComparison.OrdinalIgnoreCase), name);
            Assert.False(name.Contains("null", StringComparison.OrdinalIgnoreCase), name);
            Assert.False(name.Contains("Untitled", StringComparison.OrdinalIgnoreCase), name);
            Assert.False(existing.Contains(name, StringComparer.OrdinalIgnoreCase), $"Duplicate generated: {name}");
            existing.Add(name);
        }
    }

    private static void TestHmacValid()
    {
        var hmac = new HmacCommitmentService();
        var round = hmac.CreateRound(GameRulesService.DefaultMoves);

        Assert.Equal(64, round.CommitmentHex.Length);
        Assert.Equal(64, round.SecretKeyHex.Length);
        Assert.False(round.IsResolved, "Round must start unresolved");

        var verify = hmac.VerifyCommitment(round.CommitmentHex, round.SecretKeyHex, round.CanonicalMessage);
        Assert.True(verify.IsValid, verify.Message);
        Assert.Equal(round.CommitmentHex, verify.RecomputedCommitment);
    }

    private static void TestHmacTamperedKey()
    {
        var hmac = new HmacCommitmentService();
        var round = hmac.CreateRound(GameRulesService.DefaultMoves);
        string tamperedKey = (round.SecretKeyHex[0] == 'a' ? 'b' : 'a') + round.SecretKeyHex[1..];
        var verify = hmac.VerifyCommitment(round.CommitmentHex, tamperedKey, round.CanonicalMessage);
        Assert.False(verify.IsValid, "Tampered secret key must fail verification");
    }

    private static void TestHmacTamperedMove()
    {
        var hmac = new HmacCommitmentService();
        var round = hmac.CreateRound(GameRulesService.DefaultMoves);
        string otherMove = GameRulesService.DefaultMoves.First(m => m != round.ComputerMove);
        string tamperedMessage = hmac.BuildCanonicalMessage(round.RoundId, otherMove, round.MovesSnapshot);
        var verify = hmac.VerifyCommitment(round.CommitmentHex, round.SecretKeyHex, tamperedMessage);
        Assert.False(verify.IsValid, "Tampered computer move must fail verification");
    }

    private static void TestHmacTamperedCommitment()
    {
        var hmac = new HmacCommitmentService();
        var round = hmac.CreateRound(GameRulesService.DefaultMoves);
        string tamperedCommitment = (round.CommitmentHex[0] == '0' ? '1' : '0') + round.CommitmentHex[1..];
        var verify = hmac.VerifyCommitment(tamperedCommitment, round.SecretKeyHex, round.CanonicalMessage);
        Assert.False(verify.IsValid, "Tampered commitment must fail verification");
    }

    private static void TestSingleResolution()
    {
        var rules = new GameRulesService();
        var hmac = new HmacCommitmentService();
        var sessionService = new GameSessionService(rules, hmac);
        var session = new TestSession("session-1");

        var start = sessionService.StartRound(session);
        var first = sessionService.PlayRound(session, new PlayRoundRequest(start.RoundId, 0));
        Assert.Equal(StatusCodes.Status200OK, first.StatusCode);
        Assert.NotNull(first.Response);
        Assert.Equal(start.Commitment, first.Response!.Commitment);
        Assert.True(hmac.VerifyCommitment(
            first.Response.Commitment,
            first.Response.SecretKey,
            first.Response.CanonicalMessage).IsValid, "Revealed values must verify");

        var second = sessionService.PlayRound(session, new PlayRoundRequest(start.RoundId, 1));
        Assert.Equal(StatusCodes.Status409Conflict, second.StatusCode);
        Assert.Null(second.Response);
    }

    private static void TestSessionIsolation()
    {
        var rules = new GameRulesService();
        var hmac = new HmacCommitmentService();
        var sessionService = new GameSessionService(rules, hmac);
        var sessionA = new TestSession("browser-a");
        var sessionB = new TestSession("browser-b");

        var roundA = sessionService.StartRound(sessionA);
        var roundB = sessionService.StartRound(sessionB);
        Assert.NotEqual(roundA.RoundId, roundB.RoundId);

        var crossAttempt = sessionService.PlayRound(sessionB, new PlayRoundRequest(roundA.RoundId, 0));
        Assert.Equal(StatusCodes.Status400BadRequest, crossAttempt.StatusCode);
        Assert.Null(crossAttempt.Response);

        var validA = sessionService.PlayRound(sessionA, new PlayRoundRequest(roundA.RoundId, 0));
        Assert.Equal(StatusCodes.Status200OK, validA.StatusCode);
    }
}
