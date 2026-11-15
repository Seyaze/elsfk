using System.Globalization;
using System.Security;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Tetris.Core;

/// <summary>
/// XML 高分记录存储。
/// 设计目标：任何文件级异常（缺失、损坏、被占用、目录只读、无权限）都不能让程序崩溃。
/// 主路径失败时自动尝试备用路径；损坏文件会被隔离备份后按 0 分继续运行。
/// </summary>
public sealed class HighScoreStore
{
    public const int CurrentVersion = 1;
    private const int MaxSaveAttempts = 3;
    private const int RetryDelayMilliseconds = 40;

    private readonly string[] _paths;

    public HighScoreStore(string primaryPath, string? fallbackPath = null)
    {
        if (string.IsNullOrWhiteSpace(primaryPath))
        {
            throw new ArgumentException("主存档路径不能为空。", nameof(primaryPath));
        }

        PrimaryPath = primaryPath;
        FallbackPath = string.IsNullOrWhiteSpace(fallbackPath) ? null : fallbackPath;
        _paths = FallbackPath is null ? new[] { primaryPath } : new[] { primaryPath, FallbackPath };
    }

    public string PrimaryPath { get; }

    public string? FallbackPath { get; }

    /// <summary>最近一次加载/保存遇到的可恢复问题（用于界面提示），没有问题时为 null。</summary>
    public string? LastWarning { get; private set; }

    /// <summary>最近一次保存失败的原因；保存成功或未尝试时为 null。</summary>
    public string? LastError { get; private set; }

    /// <summary>读取最高分。文件缺失、损坏或不可读时返回 0，不抛异常。</summary>
    public int Load()
    {
        LastWarning = null;
        LastError = null;
        var best = 0;

        foreach (var path in _paths)
        {
            try
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                var score = ParseScore(File.ReadAllText(path, Encoding.UTF8));
                best = Math.Max(best, score);
            }
            catch (Exception ex) when (IsCorruptData(ex))
            {
                var backup = TryQuarantine(path);
                LastWarning = backup is null
                    ? $"存档“{path}”内容损坏（{ex.Message}），已按 0 分继续。"
                    : $"存档“{path}”内容损坏，已备份为“{backup}”，按 0 分继续。";
            }
            catch (Exception ex) when (IsRecoverableFileError(ex))
            {
                LastWarning = $"无法读取存档“{path}”：{ex.Message}。本次按 0 分继续。";
            }
        }

        return best;
    }

    /// <summary>把最高分写入磁盘（保留已有更大值）。成功返回 true；失败返回 false 并写入 <see cref="LastError"/>。</summary>
    public bool Save(int score)
    {
        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "最高分不能为负数。");
        }

        LastError = null;

        // 与磁盘上的值取较大者，避免并发或多实例运行时把高分改小。
        var effective = score;
        foreach (var path in _paths)
        {
            try
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                effective = Math.Max(effective, ParseScore(File.ReadAllText(path, Encoding.UTF8)));
            }
            catch (Exception ex) when (IsRecoverableFileError(ex) || IsCorruptData(ex))
            {
                // 读不到旧值时不必失败，继续尝试写入。
            }
        }

        foreach (var path in _paths)
        {
            try
            {
                WriteAtomically(path, effective);
                return true;
            }
            catch (Exception ex) when (IsRecoverableFileError(ex) || IsCorruptData(ex))
            {
                LastError = $"写入“{path}”失败：{ex.Message}";
            }
        }

        return false;
    }

    /// <summary>exe 同目录为主路径，%LOCALAPPDATA%\Tetris 为只读目录时的备用路径。</summary>
    public static (string Primary, string Fallback) GetDefaultPaths()
    {
        var primary = Path.Combine(AppContext.BaseDirectory, "highscore.xml");
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var fallback = string.IsNullOrWhiteSpace(local)
            ? Path.Combine(Path.GetTempPath(), "Tetris", "highscore.xml")
            : Path.Combine(local, "Tetris", "highscore.xml");
        return (primary, fallback);
    }

    private static int ParseScore(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidDataException("存档内容为空。");
        }

        var document = XDocument.Parse(text);
        var root = document.Root ?? throw new InvalidDataException("XML 缺少根元素。");
        if (!string.Equals(root.Name.LocalName, "HighScore", StringComparison.Ordinal))
        {
            throw new InvalidDataException("根元素不是 HighScore。");
        }

        var scoreElement = root.Element("Score") ?? throw new InvalidDataException("缺少 Score 元素。");
        var raw = scoreElement.Value.Trim();
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var score) || score < 0)
        {
            throw new InvalidDataException($"Score 值无效：{raw}。");
        }

        return score;
    }

    private static void WriteAtomically(string path, int score)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(tempPath, BuildXml(score), new UTF8Encoding(false));

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    File.Move(tempPath, path, overwrite: true);
                    return;
                }
                catch (IOException) when (attempt < MaxSaveAttempts)
                {
                    Thread.Sleep(RetryDelayMilliseconds);
                }
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch
            {
                // 清理临时文件失败不应影响主流程。
            }
        }
    }

    private static string BuildXml(int score)
    {
        var root = new XElement(
            "HighScore",
            new XAttribute("version", CurrentVersion),
            new XElement("Score", score.ToString(CultureInfo.InvariantCulture)),
            new XElement("AchievedAt", DateTimeOffset.Now.ToString("o", CultureInfo.InvariantCulture)));
        var xml = root.ToString();
        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + Environment.NewLine + xml;
    }

    private static string? TryQuarantine(string path)
    {
        try
        {
            var stamp = DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            var backup = $"{path}.corrupt-{stamp}";
            File.Move(path, backup, overwrite: true);
            return backup;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsCorruptData(Exception ex) =>
        ex is XmlException or InvalidDataException;

    private static bool IsRecoverableFileError(Exception ex) =>
        ex is IOException
            or UnauthorizedAccessException
            or SecurityException
            or ArgumentException
            or NotSupportedException;
}
