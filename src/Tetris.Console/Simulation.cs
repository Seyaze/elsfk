using System.Diagnostics;
using System.Text.Json;
using Tetris.Core;

namespace Tetris.App;

public sealed class SimulationResult
{
    public required GameSession Session { get; init; }

    public int PiecesPlaced { get; init; }

    public double ElapsedMilliseconds { get; init; }

    public double AverageAiMicroseconds { get; init; }
}

/// <summary>无界面的自动演示与性能测量逻辑，不依赖 Console。</summary>
public static class Simulation
{
    public static SimulationResult RunAi(GameSettings settings, int seed, int pieceLimit)
    {
        var session = GameSession.CreateNew(settings.Catalog, settings.Rules, seed);
        var ai = new AiPlayer();
        var stopwatch = Stopwatch.StartNew();
        long aiTicks = 0;
        var placed = 0;

        while (!session.State.GameOver && placed < pieceLimit)
        {
            var start = Stopwatch.GetTimestamp();
            var move = ai.FindBestMove(session.State);
            aiTicks += Stopwatch.GetTimestamp() - start;
            if (move is null)
            {
                break;
            }

            AiMover.Apply(session, move.Value);
            placed++;
        }

        stopwatch.Stop();
        var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
        var averageAiUs = placed == 0
            ? 0
            : aiTicks * 1_000_000.0 / Stopwatch.Frequency / placed;

        return new SimulationResult
        {
            Session = session,
            PiecesPlaced = placed,
            ElapsedMilliseconds = elapsedMs,
            AverageAiMicroseconds = averageAiUs,
        };
    }

    public sealed record Benchmark(int UpdateCalls, double UpdateAverageMicroseconds, int AiMoves, double AiAverageMicroseconds);

    public static Benchmark RunBenchmark(GameSettings settings, int iterations)
    {
        var session = GameSession.CreateNew(settings.Catalog, settings.Rules, seed: 12345);
        long updateTicks = 0;
        var updates = 0;
        for (var i = 0; i < iterations; i++)
        {
            if (session.State.GameOver)
            {
                session = GameSession.CreateNew(settings.Catalog, settings.Rules, seed: i + 1);
            }

            var start = Stopwatch.GetTimestamp();
            session.Update(1.0 / 60.0);
            updateTicks += Stopwatch.GetTimestamp() - start;
            updates++;
        }

        var ai = new AiPlayer();
        long aiTicks = 0;
        var aiMoves = 0;
        for (var seed = 1; seed <= 10; seed++)
        {
            var state = GameState.Create(settings.Catalog, settings.Rules, seed * 997);
            for (var moveIndex = 0; moveIndex < 100 && !state.GameOver; moveIndex++)
            {
                var start = Stopwatch.GetTimestamp();
                var move = ai.FindBestMove(state);
                aiTicks += Stopwatch.GetTimestamp() - start;
                if (move is null)
                {
                    break;
                }

                AiMover.Apply(new GameSession(state), move.Value);
                aiMoves++;
            }
        }

        return new Benchmark(
            updates,
            updateTicks * 1_000_000.0 / Stopwatch.Frequency / Math.Max(1, updates),
            aiMoves,
            aiTicks * 1_000_000.0 / Stopwatch.Frequency / Math.Max(1, aiMoves));
    }

    public static string StatsJson(SimulationResult result, int seed)
    {
        var state = result.Session.State;
        var payload = new
        {
            mode = "simulate",
            seed,
            piecesPlaced = result.PiecesPlaced,
            score = state.Score,
            scoreHex = "0x" + state.Score.ToString("X"),
            lines = state.LinesCleared,
            level = state.Level,
            gameOver = state.GameOver,
            elapsedMilliseconds = Math.Round(result.ElapsedMilliseconds, 3),
            aiAverageMicroseconds = Math.Round(result.AverageAiMicroseconds, 3),
        };
        return JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
    }
}
