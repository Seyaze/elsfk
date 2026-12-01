"""把 `--ansi-out` 导出的真实控制台整帧渲染为终端风格截图。

用法：
    python tools/ansi_frame_to_png.py docs/demo-frame.ansi docs/screenshots/gameplay.png

说明：这是把 ConsoleRenderer 实际输出的字符串（含 ANSI 颜色）画成图片，
不是另画的示意图；方块仍是控制台里的字符块。
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CONSOLAS = "C:/Windows/Fonts/consola.ttf"
MSYH = "C:/Windows/Fonts/msyh.ttc"

BG = "#0C0C10"
TEXT = "#D6DEEB"
DIM = "#6B7280"

ANSI_RE = re.compile(r"\x1b\[([0-9;]*)m")

COLORS = {
    "30": "#1E1E28",
    "31": "#E06C75",
    "32": "#98C379",
    "33": "#E5C07B",
    "34": "#61AFEF",
    "35": "#C678DD",
    "36": "#56B6C2",
    "37": "#D6DEEB",
    "90": "#6B7280",
    "91": "#FF7B72",
    "92": "#7EE787",
    "93": "#FFD866",
    "94": "#79C0FF",
    "95": "#D2A8FF",
    "96": "#56D4DD",
    "97": "#F0F6FC",
}


def is_wide(ch: str) -> bool:
    code = ord(ch)
    return (
        0x1100 <= code <= 0x115F
        or 0x2E80 <= code <= 0xA4CF
        or 0xAC00 <= code <= 0xD7A3
        or 0xF900 <= code <= 0xFAFF
        or 0xFE30 <= code <= 0xFE4F
        or 0xFF00 <= code <= 0xFF60
        or 0xFFE0 <= code <= 0xFFE6
    )


def parse_line(line: str):
    """返回 [(字符, 颜色码或 None, 是否宽字符)]，忽略 ANSI 转义。"""
    cells = []
    color = None
    i = 0
    while i < len(line):
        if line[i] == "\x1b":
            match = ANSI_RE.match(line, i)
            if match:
                params = match.group(1)
                color = None if params in ("", "0") else params.split(";")[-1]
                i = match.end()
                continue
            i += 1
            continue
        ch = line[i]
        cells.append((ch, color, is_wide(ch)))
        i += 1
    return cells


def render(ansi_path: Path, out_path: Path) -> None:
    raw = ansi_path.read_text(encoding="utf-8")
    lines = raw.splitlines()

    cell_w = 18
    cell_h = 34
    pad = 28
    top = 22

    max_width = 0
    for line in lines:
        width = sum(2 if wide else 1 for _, _, wide in parse_line(line))
        max_width = max(max_width, width)

    img_w = pad * 2 + max_width * cell_w
    img_h = top + len(lines) * cell_h + pad
    img = Image.new("RGB", (img_w, img_h), BG)
    draw = ImageDraw.Draw(img)

    # 细微的终端边框，不模拟产品界面
    draw.rounded_rectangle((6, 6, img_w - 7, img_h - 7), radius=10, outline="#232A3A", width=2)

    f_ascii = ImageFont.truetype(CONSOLAS, 28)
    f_cjk = ImageFont.truetype(MSYH, 27)

    for row, line in enumerate(lines):
        x = pad
        y = top + row * cell_h
        for ch, color_code, wide in parse_line(line):
            color = COLORS.get(color_code or "", TEXT)
            advance = 2 if wide else 1

            if ch == "█":
                # 终端里的 "██" 实际是两个整块字符，这里按格画成实心块
                draw.rectangle(
                    (x, y + 3, x + cell_w * advance, y + cell_h - 5),
                    fill=color,
                )
            elif ch == "░":
                draw.rectangle(
                    (x + 1, y + 5, x + cell_w * advance - 2, y + cell_h - 7),
                    fill="#39445C",
                    outline="#5A6A94",
                    width=1,
                )
            elif ch == " ":
                pass
            elif ch in "─│┌┐└┘":
                # 用线条画边框，避免字体 glyph 之间出现空隙
                mid_y = y + cell_h * 0.55
                mid_x = x + cell_w * 0.5
                if ch == "─":
                    draw.line((x, mid_y, x + cell_w, mid_y), fill=color, width=2)
                elif ch == "│":
                    draw.line((mid_x, y, mid_x, y + cell_h), fill=color, width=2)
                elif ch == "┌":
                    draw.line((mid_x, mid_y, x + cell_w, mid_y), fill=color, width=2)
                    draw.line((mid_x, mid_y, mid_x, y + cell_h), fill=color, width=2)
                elif ch == "┐":
                    draw.line((x, mid_y, mid_x, mid_y), fill=color, width=2)
                    draw.line((mid_x, mid_y, mid_x, y + cell_h), fill=color, width=2)
                elif ch == "└":
                    draw.line((mid_x, mid_y, x + cell_w, mid_y), fill=color, width=2)
                    draw.line((mid_x, y, mid_x, mid_y), fill=color, width=2)
                elif ch == "┘":
                    draw.line((x, mid_y, mid_x, mid_y), fill=color, width=2)
                    draw.line((mid_x, y, mid_x, mid_y), fill=color, width=2)
            else:
                font = f_cjk if wide else f_ascii
                draw.text((x, y - 1), ch, font=font, fill=color)

            x += cell_w * advance

    out_path.parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path)
    print(out_path)


def main() -> int:
    if len(sys.argv) < 3:
        print("用法: python tools/ansi_frame_to_png.py <frame.ansi> <out.png>")
        return 2
    render(Path(sys.argv[1]), Path(sys.argv[2]))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
