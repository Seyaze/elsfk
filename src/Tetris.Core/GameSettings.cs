using System.Text.Json;

namespace Tetris.Core;

/// <summary>配置加载结果：即使配置文件损坏，也会返回一份可用的默认配置，并给出警告。</summary>
public sealed class GameSettingsLoadResult
{
    public GameSettingsLoadResult(GameSettings settings, IReadOnlyList<string> warnings)
    {
        Settings = settings;
        Warnings = warnings;
    }

    public GameSettings Settings { get; }

    public IReadOnlyList<string> Warnings { get; }
}

/// <summary>
/// 可扩展配置：方块形状、计分方式和重力参数都可以从 JSON 覆盖，核心代码无需改动。
/// 默认使用需求规定的 12×16 棋盘、7 种方块、每行 100 分、每 10 行升一级。
/// </summary>
public sealed class GameSettings
{
    public GameSettings(TetrominoCatalog catalog, GameRules rules)
    {
        Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        Rules = rules ?? throw new ArgumentNullException(nameof(rules));
    }

    public TetrominoCatalog Catalog { get; }

    public GameRules Rules { get; }

    public static GameSettings CreateDefault() => new(TetrominoCatalog.Default, GameRules.Default);

    /// <summary>从文件加载配置；文件不存在或解析失败时回退到默认配置。</summary>
    public static GameSettingsLoadResult LoadFromFile(string? path)
    {
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(path))
        {
            return new GameSettingsLoadResult(CreateDefault(), warnings);
        }

        if (!File.Exists(path))
        {
            warnings.Add($"未找到配置文件“{path}”，使用内置默认配置。");
            return new GameSettingsLoadResult(CreateDefault(), warnings);
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            warnings.Add($"配置文件“{path}”无法读取（{ex.Message}），使用内置默认配置。");
            return new GameSettingsLoadResult(CreateDefault(), warnings);
        }

        return LoadFromJson(json, path, warnings);
    }

    /// <summary>从 JSON 字符串加载配置，便于测试。</summary>
    public static GameSettingsLoadResult LoadFromJson(string json, string sourceName = "<json>")
    {
        return LoadFromJson(json, sourceName, new List<string>());
    }

    private static GameSettingsLoadResult LoadFromJson(string json, string sourceName, List<string> warnings)
    {
        ConfigDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<ConfigDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            warnings.Add($"配置文件“{sourceName}”不是合法 JSON（{ex.Message}），使用内置默认配置。");
            return new GameSettingsLoadResult(CreateDefault(), warnings);
        }

        if (dto is null)
        {
            warnings.Add($"配置文件“{sourceName}”内容为空，使用内置默认配置。");
            return new GameSettingsLoadResult(CreateDefault(), warnings);
        }

        var catalog = BuildCatalog(dto, warnings);
        var rules = BuildRules(dto, warnings);
        return new GameSettingsLoadResult(new GameSettings(catalog, rules), warnings);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
    };

    private static TetrominoCatalog BuildCatalog(ConfigDto dto, List<string> warnings)
    {
        var catalog = TetrominoCatalog.Default;
        if (dto.Shapes is not { Count: > 0 })
        {
            return catalog;
        }

        var parsed = new List<TetrominoShape>();
        foreach (var shapeDto in dto.Shapes)
        {
            try
            {
                parsed.Add(ParseShape(shapeDto));
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException)
            {
                warnings.Add($"跳过形状“{shapeDto?.Name}”：{ex.Message}");
            }
        }

        if (parsed.Count == 0)
        {
            return catalog;
        }

        try
        {
            return catalog.Merge(parsed);
        }
        catch (ArgumentException ex)
        {
            warnings.Add($"形状配置无效（{ex.Message}），保留默认形状。");
            return catalog;
        }
    }

    private static TetrominoShape ParseShape(ShapeDto? dto)
    {
        if (dto is null)
        {
            throw new ArgumentException("形状定义为空。");
        }

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new ArgumentException("形状缺少 name。");
        }

        if (dto.Rotations is not { Count: > 0 })
        {
            throw new ArgumentException("形状缺少 rotations。");
        }

        var size = dto.Size > 0 ? dto.Size : dto.Rotations[0]?.Length ?? 0;
        if (size < 2 || size > 8)
        {
            throw new ArgumentException($"size 必须是 2–8，实际为 {size}。");
        }

        if (dto.Rotations.Count != size)
        {
            throw new ArgumentException($"rotations 需要提供 {size} 行（基础朝向），实际为 {dto.Rotations.Count} 行。");
        }

        var matrix = new bool[size, size];
        for (var r = 0; r < size; r++)
        {
            var rowText = dto.Rotations[r];
            if (rowText is null || rowText.Length != size)
            {
                throw new ArgumentException($"第 {r} 行长度必须为 {size}。");
            }

            for (var c = 0; c < size; c++)
            {
                var ch = rowText[c];
                if (ch is not ('.' or '#'))
                {
                    throw new FormatException($"第 {r} 行包含非法字符“{ch}”，只能使用 '.' 或 '#'。");
                }

                matrix[r, c] = ch == '#';
            }
        }

        var rotations = TetrominoFactory.ExpandRotations(matrix);
        var color = dto.Color is >= 1 and <= 15 ? dto.Color : 1;
        return new TetrominoShape(dto.Name.Trim(), color, size, rotations);
    }

    private static GameRules BuildRules(ConfigDto dto, List<string> warnings)
    {
        var linesPerLevel = dto.LinesPerLevel ?? 10;
        if (linesPerLevel <= 0)
        {
            warnings.Add($"linesPerLevel={linesPerLevel} 无效，使用 10。");
            linesPerLevel = 10;
        }

        var perLine = dto.Scoring?.PerLine ?? 100;
        if (perLine < 0)
        {
            warnings.Add($"scoring.perLine={perLine} 无效，使用 100。");
            perLine = 100;
        }

        IScoreRule scoreRule;
        if (dto.Scoring?.LinesToPoints is { Count: > 0 } table)
        {
            var points = new Dictionary<int, int>();
            foreach (var (key, value) in table)
            {
                if (int.TryParse(key, out var lines) && lines > 0 && value >= 0)
                {
                    points[lines] = value;
                }
                else
                {
                    warnings.Add($"忽略无效计分项 {key}={value}。");
                }
            }

            scoreRule = points.Count > 0 ? new TableScoreRule(points, perLine) : new LinearScoreRule(perLine);
        }
        else
        {
            scoreRule = new LinearScoreRule(perLine);
        }

        var baseMs = dto.Gravity?.BaseMs ?? 800;
        var factor = dto.Gravity?.Factor ?? 0.85;
        var minMs = dto.Gravity?.MinMs ?? 90;

        if (baseMs is < 20 or > 10_000)
        {
            warnings.Add($"gravity.baseMs={baseMs} 超出范围，使用 800。");
            baseMs = 800;
        }

        if (factor is <= 0.5 or >= 1.0)
        {
            warnings.Add($"gravity.factor={factor} 超出范围，使用 0.85。");
            factor = 0.85;
        }

        if (minMs < 10 || minMs > baseMs)
        {
            warnings.Add($"gravity.minMs={minMs} 无效，使用 90。");
            minMs = Math.Min(90, baseMs);
        }

        return new GameRules(scoreRule, linesPerLevel, baseMs, factor, minMs);
    }

    private sealed class ConfigDto
    {
        public List<ShapeDto>? Shapes { get; set; }

        public ScoringDto? Scoring { get; set; }

        public int? LinesPerLevel { get; set; }

        public GravityDto? Gravity { get; set; }
    }

    private sealed class ShapeDto
    {
        public string? Name { get; set; }

        public int Color { get; set; }

        public int Size { get; set; }

        public List<string>? Rotations { get; set; }
    }

    private sealed class ScoringDto
    {
        public int? PerLine { get; set; }

        public Dictionary<string, int>? LinesToPoints { get; set; }
    }

    private sealed class GravityDto
    {
        public double? BaseMs { get; set; }

        public double? Factor { get; set; }

        public double? MinMs { get; set; }
    }
}
