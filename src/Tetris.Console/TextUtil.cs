using System.Text;

namespace Tetris.App;

/// <summary>终端文本宽度工具：中文/全角字符按 2 列计算，ANSI 转义序列不参与宽度。</summary>
public static class TextUtil
{
    public static int DisplayWidth(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var width = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (ch == '\u001b')
            {
                while (i < text.Length && text[i] != 'm')
                {
                    i++;
                }

                continue;
            }

            if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                width += 2;
                i++;
                continue;
            }

            width += IsWide(ch) ? 2 : 1;
        }

        return width;
    }

    public static string PadRight(string text, int width)
    {
        var current = DisplayWidth(text);
        if (current >= width)
        {
            return text;
        }

        return text + new string(' ', width - current);
    }

    public static string Center(string text, int width)
    {
        var current = DisplayWidth(text);
        if (current >= width)
        {
            return text;
        }

        var left = (width - current) / 2;
        return new string(' ', left) + text + new string(' ', width - current - left);
    }

    public static string Truncate(string text, int maxWidth)
    {
        if (DisplayWidth(text) <= maxWidth)
        {
            return text;
        }

        var builder = new StringBuilder();
        var width = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            var charWidth = char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])
                ? 2
                : IsWide(ch) ? 2 : 1;

            if (width + charWidth > maxWidth)
            {
                break;
            }

            builder.Append(ch);
            if (charWidth == 2 && char.IsHighSurrogate(ch) && i + 1 < text.Length)
            {
                builder.Append(text[++i]);
            }

            width += charWidth;
        }

        return builder.ToString();
    }

    private static bool IsWide(char ch)
    {
        return ch switch
        {
            >= '\u1100' and <= '\u115F' => true,
            >= '\u2E80' and <= '\uA4CF' => true,
            >= '\uAC00' and <= '\uD7A3' => true,
            >= '\uF900' and <= '\uFAFF' => true,
            >= '\uFE30' and <= '\uFE4F' => true,
            >= '\uFF00' and <= '\uFF60' => true,
            >= '\uFFE0' and <= '\uFFE6' => true,
            _ => false,
        };
    }
}
