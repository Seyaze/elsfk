using System.Text;
using Tetris.Core;

namespace Tetris.App;

/// <summary>界面状态（不属于游戏规则，单独传给渲染器）。</summary>
public sealed class UiStatus
{
    public bool Paused { get; set; }

    public bool AiEnabled { get; set; }

    public int HighScore { get; set; }

    public bool UseAnsi { get; set; }

    public string? Message { get; set; }
}

/// <summary>
/// 纯文本渲染器：输入 <see cref="GameState"/>，输出可直接写入控制台（或保存为文本）的整帧画面。
/// 不读取键盘、不依赖控制台 API，因此可以在测试/演示中脱离窗口渲染。
/// </summary>
public sealed class ConsoleRenderer
{
    public const int MinWidth = 62;
    public const int MinHeight = 26;

    private readonly TetrominoCatalog _catalog;

    public ConsoleRenderer(TetrominoCatalog catalog)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
    }

    public string Render(GameState state, UiStatus status)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(status);

        var innerWidth = state.Board.Width * 2;
        var boardRows = new List<string>(state.Board.Height);
        for (var y = 0; y < state.Board.Height; y++)
        {
            boardRows.Add(BuildRow(state, y, status.UseAnsi));
        }

        if (status.Paused)
        {
            boardRows[7] = OverlayRow("已暂停", innerWidth);
            boardRows[8] = OverlayRow("按 P 继续", innerWidth);
        }
        else if (state.GameOver)
        {
            boardRows[6] = OverlayRow("GAME OVER", innerWidth);
            boardRows[8] = OverlayRow($"得分 0x{state.Score:X}", innerWidth);
            boardRows[9] = OverlayRow("按 R 重新开始", innerWidth);
        }

        var left = new List<string>
        {
            TextUtil.Center("俄罗斯方块 TETRIS", innerWidth),
            "┌" + new string('─', innerWidth) + "┐",
        };
        left.AddRange(boardRows);
        left.Add("└" + new string('─', innerWidth) + "┘");

        var right = BuildPanel(state, status);

        var width = new[] { left.Max(TextUtil.DisplayWidth), right.Max(TextUtil.DisplayWidth) }.Max();
        width = Math.Max(width, innerWidth + 2);

        var lines = new List<string>();
        for (var i = 0; i < Math.Max(left.Count, right.Count); i++)
        {
            var leftLine = i < left.Count ? left[i] : string.Empty;
            var rightLine = i < right.Count ? right[i] : string.Empty;
            lines.Add(TextUtil.PadRight(leftLine, innerWidth + 2) + "   " + rightLine);
        }

        var message = TextUtil.Truncate(status.Message ?? string.Empty, width);
        lines.Add(TextUtil.PadRight(message, width));

        return string.Join('\n', lines);
    }

    private string BuildRow(GameState state, int y, bool ansi)
    {
        var builder = new StringBuilder("│");
        var piece = state.Current;
        var shape = piece is { } current ? state.Catalog[current.ShapeIndex] : null;

        for (var x = 0; x < state.Board.Width; x++)
        {
            var isCurrent = piece is { } p
                            && shape is not null
                            && x >= p.X && y >= p.Y
                            && x - p.X < shape.Size && y - p.Y < shape.Size
                            && shape.IsFilled(p.Rotation, y - p.Y, x - p.X);

            if (isCurrent && shape is not null)
            {
                AppendCell(builder, "██", shape.ColorIndex, ansi);
            }
            else if (state.Board[x, y] != 0)
            {
                AppendCell(builder, "██", state.Board[x, y], ansi);
            }
            else if (IsGhostCell(state, x, y))
            {
                AppendCell(builder, "░░", 90, ansi);
            }
            else
            {
                builder.Append("  ");
            }
        }

        return builder.Append('│').ToString();
    }

    private static bool IsGhostCell(GameState state, int x, int y)
    {
        if (state.Current is not { } piece || state.GhostY is not { } ghostY || ghostY == piece.Y)
        {
            return false;
        }

        var shape = state.Catalog[piece.ShapeIndex];
        var row = y - ghostY;
        var column = x - piece.X;
        return row >= 0 && row < shape.Size
                        && column >= 0 && column < shape.Size
                        && shape.IsFilled(piece.Rotation, row, column);
    }

    private static void AppendCell(StringBuilder builder, string text, int colorIndex, bool ansi)
    {
        if (!ansi)
        {
            builder.Append(text);
            return;
        }

        builder.Append("\u001b[").Append(ColorCode(colorIndex)).Append('m').Append(text).Append("\u001b[0m");
    }

    private List<string> BuildPanel(GameState state, UiStatus status)
    {
        var lines = new List<string>
        {
            "分数(十六进制)",
            "0x" + state.Score.ToString("X"),
            $"等级 {state.Level}   消行 {state.LinesCleared}",
            "最高分 0x" + status.HighScore.ToString("X"),
            $"速度 {state.Rules.DropIntervalMilliseconds(state.Level):0} ms/格",
            "下一个",
        };

        var next = state.NextPieces(1);
        if (next.Count > 0)
        {
            var shape = state.Catalog[next[0]];
            var matrix = shape.GetRotation(0);
            for (var row = 0; row < 4; row++)
            {
                var builder = new StringBuilder("  ");
                for (var column = 0; column < 4; column++)
                {
                    var filled = row < shape.Size && column < shape.Size && matrix[row, column];
                    if (filled)
                    {
                        builder.Append(status.UseAnsi
                            ? $"\u001b[{ColorCode(shape.ColorIndex)}m██\u001b[0m"
                            : "██");
                    }
                    else
                    {
                        builder.Append("  ");
                    }
                }

                lines.Add(builder.ToString());
            }
        }
        else
        {
            lines.AddRange(new[] { "  ", "  ", "  ", "  " });
        }

        lines.Add(string.Empty);
        lines.Add("操作");
        lines.Add("←→ 移动  ↑ 旋转");
        lines.Add("↓ 软降  空格 硬降");
        lines.Add("P 暂停  R 重开");
        lines.Add("Tab AI 演示");
        lines.Add("Esc 退出");
        lines.Add("AI: " + (status.AiEnabled ? "开" : "关"));

        return lines;
    }

    private static string OverlayRow(string text, int innerWidth) =>
        "│" + TextUtil.Center(text, innerWidth) + "│";

    private static string ColorCode(int colorIndex) => colorIndex switch
    {
        1 => "36",
        2 => "34",
        3 => "33",
        4 => "93",
        5 => "32",
        6 => "35",
        7 => "31",
        8 => "92",
        9 => "96",
        10 => "95",
        11 => "94",
        12 => "91",
        13 => "97",
        14 => "90",
        _ => "37",
    };
}
