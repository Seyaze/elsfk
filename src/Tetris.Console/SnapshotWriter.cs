using System.Text;
using System.Text.Json;
using Tetris.Core;

namespace Tetris.App;

/// <summary>把游戏状态导出为 JSON，供截图脚本或外部分析工具使用。</summary>
public static class SnapshotWriter
{
    public static void Save(GameState state, string path, int highScore, bool paused)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("快照路径不能为空。", nameof(path));
        }

        var cells = new int[state.Board.Height][];
        for (var y = 0; y < state.Board.Height; y++)
        {
            cells[y] = new int[state.Board.Width];
            for (var x = 0; x < state.Board.Width; x++)
            {
                cells[y][x] = state.Board[x, y];
            }
        }

        object? current = null;
        if (state.Current is { } piece)
        {
            current = new
            {
                shape = piece.ShapeIndex,
                rotation = piece.Rotation,
                x = piece.X,
                y = piece.Y,
            };
        }

        var payload = new
        {
            width = state.Board.Width,
            height = state.Board.Height,
            cells,
            current,
            ghostY = state.GhostY,
            next = state.NextPieces(3),
            shapes = Enumerable.Range(0, state.Catalog.Count).Select(i => new
            {
                name = state.Catalog[i].Name,
                color = state.Catalog[i].ColorIndex,
                size = state.Catalog[i].Size,
                rotations = Enumerable.Range(0, state.Catalog[i].RotationCount)
                    .Select(r => ToRows(state.Catalog[i].GetRotation(r)))
                    .ToArray(),
            }),
            score = state.Score,
            scoreHex = "0x" + state.Score.ToString("X"),
            lines = state.LinesCleared,
            level = state.Level,
            highScore,
            gameOver = state.GameOver,
            paused,
            seed = state.Seed,
            spawned = state.SpawnedPieces,
        };

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(
            fullPath,
            JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(false));
    }

    private static string[] ToRows(bool[,] matrix)
    {
        var rows = new string[matrix.GetLength(0)];
        for (var r = 0; r < matrix.GetLength(0); r++)
        {
            var builder = new StringBuilder();
            for (var c = 0; c < matrix.GetLength(1); c++)
            {
                builder.Append(matrix[r, c] ? '#' : '.');
            }

            rows[r] = builder.ToString();
        }

        return rows;
    }
}
