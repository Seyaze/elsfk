"""生成报告用的架构图（以及早期示意图的辅助代码，报告已不再使用示意图）。

用法（在仓库根目录）：
    python tools/render_screenshots.py docs/screenshots

控制台运行截图请使用：
    python tools/ansi_frame_to_png.py docs/demo-frame.ansi docs/screenshots/gameplay.png
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

FONT_CJK = "C:/Windows/Fonts/msyh.ttc"
FONT_CJK_BOLD = "C:/Windows/Fonts/msyhbd.ttc"
FONT_MONO = "C:/Windows/Fonts/consola.ttf"
FONT_MONO_BOLD = "C:/Windows/Fonts/consolab.ttf"

PALETTE = {
    1: ("#4DD0E1", "#26A7B8"),  # I cyan
    2: ("#6C8CFF", "#445FD1"),  # J blue
    3: ("#FFB74D", "#D98A2B"),  # L orange
    4: ("#FFE066", "#D9B93D"),  # O yellow
    5: ("#81C784", "#4F9A57"),  # S green
    6: ("#C084FC", "#854FC4"),  # T purple
    7: ("#F27878", "#C44A4A"),  # Z red
    8: ("#64D2A6", "#3C9B78"),
    9: ("#7FD7FF", "#479FC4"),
    10: ("#E58BFF", "#B14FD1"),
    11: ("#8AB4FF", "#4F7FD1"),
    12: ("#FF8A8A", "#C74F4F"),
    13: ("#E8EDF7", "#AAB6CC"),
    14: ("#8892A6", "#5D6779"),
    15: ("#C9D3E6", "#8F9BB0"),
}

BG = "#0B1020"
PANEL = "#141A2E"
PANEL_LIGHT = "#1B2340"
TEXT = "#E8EDF7"
MUTED = "#8B96B3"
ACCENT = "#63E6BE"


def font(path: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(path, size)


def text(draw: ImageDraw.ImageDraw, xy, content, fnt, fill=TEXT, anchor="la"):
    draw.text(xy, content, font=fnt, fill=fill, anchor=anchor)


def rounded(draw, box, radius, fill, outline=None, width=1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def make_gameplay(snapshot_path: Path, out_dir: Path) -> Path:
    # 已弃用：报告中的运行画面改为 ConsoleRenderer 实际输出的 ANSI 帧渲染图
    # （tools/ansi_frame_to_png.py），这里保留仅用于早期示意图对比。
    data = json.loads(snapshot_path.read_text(encoding="utf-8"))
    width, height = data["width"], data["height"]
    cells = data["cells"]
    shapes = data["shapes"]

    scale = 2
    img = Image.new("RGB", (1400, 900), BG)
    draw = ImageDraw.Draw(img)

    # Background subtle gradient blocks
    for i in range(900):
        shade = 10 + int(8 * i / 900)
        draw.line([(0, i), (1400, i)], fill=(shade, shade + 5, shade + 16))

    # Accent glows
    draw.ellipse((620, -260, 1200, 260), fill="#101A3A")
    draw.ellipse((-220, 620, 360, 1100), fill="#121B36")

    f_title = font(FONT_CJK_BOLD, 34)
    f_sub = font(FONT_CJK, 16)
    f_label = font(FONT_CJK, 18)
    f_small = font(FONT_CJK, 15)
    f_big = font(FONT_MONO_BOLD, 64)
    f_stat = font(FONT_MONO_BOLD, 34)
    f_ctrl_key = font(FONT_MONO_BOLD, 17)
    f_ctrl = font(FONT_CJK, 16)

    text(draw, (70, 42), "俄罗斯方块", f_title, TEXT)
    text(draw, (256, 52), "TETRIS", font(FONT_MONO_BOLD, 22), ACCENT)
    text(draw, (70, 88), "12 × 16  ·  回合制消行  ·  .NET 控制台版", f_sub, MUTED)

    # Board geometry
    cell = 38
    gap = 4
    board_x, board_y = 92, 140
    board_w = width * (cell + gap) + gap
    board_h = height * (cell + gap) + gap

    # Board shadow + frame
    rounded(draw, (board_x - 14, board_y - 14, board_x + board_w + 14, board_y + board_h + 14), 18, "#0E1428")
    rounded(draw, (board_x - 6, board_y - 6, board_x + board_w + 6, board_y + board_h + 6), 12, PANEL_LIGHT, "#2A3558", 2)

    def cell_rect(cx, cy):
        x = board_x + gap + cx * (cell + gap)
        y = board_y + gap + cy * (cell + gap)
        return x, y, x + cell, y + cell

    def draw_block(cx, cy, color, alpha=255, ghost=False):
        x0, y0, x1, y1 = cell_rect(cx, cy)
        if ghost:
            draw.rounded_rectangle((x0 + 2, y0 + 2, x1 - 2, y1 - 2), radius=7, outline="#5A6A94", width=2)
            for dx in range(0, cell, 8):
                draw.line([(x0 + dx, y1 - 3), (min(x0 + dx + 4, x1), y1 - 3)], fill="#5A6A94")
            return
        light, dark = PALETTE.get(color, PALETTE[15])
        base = Image.new("RGBA", (cell + 8, cell + 8), (0, 0, 0, 0))
        gd = ImageDraw.Draw(base)
        gd.rounded_rectangle((4, 4, 4 + cell, 4 + cell), radius=7, fill=light, outline=dark, width=2)
        gd.rounded_rectangle((8, 7, 4 + cell - 8, 4 + cell // 2), radius=4, fill="#FFFFFF30")
        gd.line([(8, 4 + cell - 7), (4 + cell - 8, 4 + cell - 7)], fill=dark + "AA", width=2)
        img.paste(base, (x0 - 4, y0 - 4), base)

    # Draw locked cells
    for y in range(height):
        for x in range(width):
            color = cells[y][x]
            x0, y0, x1, y1 = cell_rect(x, y)
            if color:
                draw_block(x, y, color)
            else:
                draw.rounded_rectangle((x0 + 2, y0 + 2, x1 - 2, y1 - 2), radius=6, fill="#0F1524", outline="#1B2340")

    current = data.get("current")
    ghost_y = data.get("ghostY")
    if current is not None:
        shape = shapes[current["shape"]]
        rotation = current["rotation"] % len(shape["rotations"])
        matrix = shape["rotations"][rotation]
        color = shape["color"]
        for r, row in enumerate(matrix):
            for c, ch in enumerate(row):
                if ch == "#":
                    gx = current["x"] + c
                    gy = current["y"] + r
                    if 0 <= gx < width and 0 <= gy < height:
                        draw_block(gx, gy, color)

        if ghost_y is not None and ghost_y != current["y"]:
            for r, row in enumerate(matrix):
                for c, ch in enumerate(row):
                    if ch == "#":
                        gx = current["x"] + c
                        gy = ghost_y + r
                        if 0 <= gx < width and 0 <= gy < height and cells[gy][gx] == 0:
                            draw_block(gx, gy, color, ghost=True)

    # Side panel
    px, pw = 720, 610
    rounded(draw, (px, 140, px + pw, 250), 16, PANEL, "#263155", 2)
    text(draw, (px + 28, 160), "分数（十六进制）", f_label, MUTED)
    text(draw, (px + 24, 188), data["scoreHex"], f_big, ACCENT)
    text(draw, (px + pw - 30, 206), f"{data['score']} 分", f_small, MUTED, "ra")

    rounded(draw, (px, 270, px + 290, 376), 14, PANEL, "#242E4C", 2)
    text(draw, (px + 24, 288), "等级", f_small, MUTED)
    text(draw, (px + 24, 312), str(data["level"]), f_stat, TEXT)
    rounded(draw, (px + 320, 270, px + pw, 376), 14, PANEL, "#242E4C", 2)
    text(draw, (px + 344, 288), "已消行", f_small, MUTED)
    text(draw, (px + 344, 312), str(data["lines"]), f_stat, TEXT)

    text(draw, (px + 6, 398), f"最高分  0x{data['highScore']:X}", f_small, MUTED)
    text(draw, (px + 6, 424), "速度  800 ms/格     下一个", f_small, MUTED)

    # Next preview
    rounded(draw, (px + 360, 392, px + 520, 540), 16, PANEL, "#263155", 2)
    next_index = data["next"][0] if data["next"] else None
    if next_index is not None:
        shape = shapes[next_index]
        matrix = shape["rotations"][0]
        mini = 26
        mgap = 3
        total_w = len(matrix[0]) * (mini + mgap)
        total_h = len(matrix) * (mini + mgap)
        ox = px + 440 - total_w // 2
        oy = 440 - total_h // 2 + 20
        for r, row in enumerate(matrix):
            for c, ch in enumerate(row):
                if ch == "#":
                    x0 = ox + c * (mini + mgap)
                    y0 = oy + r * (mini + mgap)
                    light, dark = PALETTE.get(shape["color"], PALETTE[15])
                    draw.rounded_rectangle((x0, y0, x0 + mini, y0 + mini), radius=5, fill=light, outline=dark, width=2)

    # Controls
    rounded(draw, (px, 560, px + pw, 812), 16, PANEL, "#242E4C", 2)
    text(draw, (px + 24, 578), "操作", f_label, MUTED)
    rows = [
        ("← →", "左右移动", "↑ / X", "顺时针旋转"),
        ("↓", "软降", "Space", "硬降"),
        ("P", "暂停 / 继续", "R", "重新开始"),
        ("Tab", "AI 自动演示", "Esc", "退出"),
    ]
    for i, (k1, d1, k2, d2) in enumerate(rows):
        y = 616 + i * 44
        rounded(draw, (px + 24, y, px + 82, y + 30), 7, "#222D4E")
        text(draw, (px + 53, y + 6), k1, f_ctrl_key, ACCENT, "ma")
        text(draw, (px + 96, y + 5), d1, f_ctrl, TEXT)
        rounded(draw, (px + 330, y, px + 404, y + 30), 7, "#222D4E")
        text(draw, (px + 367, y + 6), k2, f_ctrl_key, ACCENT, "ma")
        text(draw, (px + 418, y + 5), d2, f_ctrl, TEXT)

    # Footer
    text(draw, (70, 858), "AI 自动演示", font(FONT_CJK_BOLD, 18), ACCENT)
    text(draw, (196, 860), f"seed {data['seed']} · {data['spawned']} 块 · {data['score']} 分 · {data['lines']} 行", f_sub, MUTED)
    text(draw, (1330, 858), ".NET 8 Console", f_sub, MUTED, "ra")

    out = out_dir / "gameplay.png"
    img.save(out)
    return out


def make_architecture(out_dir: Path) -> Path:
    img = Image.new("RGB", (1400, 800), "#FFFFFF")
    draw = ImageDraw.Draw(img)
    f_title = font(FONT_CJK_BOLD, 32)
    f_head = font(FONT_CJK_BOLD, 20)
    f_body = font(FONT_CJK, 15)
    f_small = font(FONT_CJK, 13)

    text(draw, (70, 34), "图 3-1  模块划分与依赖关系", f_title, "#1F2937")
    text(draw, (70, 78), "界面、测试只依赖核心逻辑；配置与存档是两条独立的数据通道，核心不反向依赖界面。", f_small, "#6B7280")

    def box(x, y, w, h, title, lines, border="#4F7FD1", title_color="#1D4ED8", fill="#FFFFFF"):
        draw.rounded_rectangle((x, y, x + w, y + h), radius=14, fill=fill, outline=border, width=2)
        draw.rounded_rectangle((x, y, x + w, y + 42), radius=14, fill="#EEF4FF")
        draw.rectangle((x + 1, y + 30, x + w - 1, y + 42), fill="#EEF4FF")
        text(draw, (x + 18, y + 10), title, f_head, title_color)
        for i, line in enumerate(lines):
            text(draw, (x + 18, y + 58 + i * 26), line, f_body, "#374151")

    # Row 1: callers
    box(70, 120, 500, 170, "Tetris.Console（可执行）", [
        "Program / App / CliOptions",
        "ConsoleRenderer：纯文本整帧渲染",
        "InteractiveGame：输入、计时、暂停、存档",
        "Simulation / SnapshotWriter / SelfTest",
    ], border="#0EA5E9", title_color="#0369A1")
    box(640, 120, 500, 170, "Tetris.Tests（xUnit 风格）", [
        "83 个测试用例",
        "碰撞 / 旋转 / 消行 / 计分 / 存档 / 复制",
        "零依赖运行器，离线可执行",
        "联网后可切换官方 xUnit",
    ], border="#8B5CF6", title_color="#6D28D9")

    # Row 2: core + AI
    box(190, 360, 780, 190, "Tetris.Core（类库，无界面依赖）", [
        "Board / Piece / TetrominoShape：棋盘与形状",
        "GameState：完整状态，可 Clone、可独立创建",
        "GameSession：移动 / 旋转 / 锁定 / 消行 / 计分 / 升级",
        "GameRules / IScoreRule / HighScoreStore",
    ], border="#2563EB", title_color="#1D4ED8")
    box(1010, 360, 300, 190, "AI 扩展", [
        "枚举 4 旋转 × 全部列",
        "模拟落子并消行",
        "高度 / 空洞 / 凹凸 / 消行评分",
        "输出旋转与列，经 AiMover 执行",
    ], border="#DB2777", title_color="#BE185D")

    # Row 3: data
    box(190, 600, 360, 150, "config/*.json", [
        "方块形状（可新增）",
        "计分表 / 重力参数",
        "损坏时回退默认值",
    ], border="#D97706", title_color="#B45309")
    box(700, 600, 330, 150, "highscore.xml", [
        "最高分 + 时间戳",
        "原子写入 / 损坏隔离",
        "主路径失败用备用路径",
    ], border="#059669", title_color="#047857")

    def arrow(x1, y1, x2, y2, label="", color="#64748B"):
        draw.line((x1, y1, x2, y2), fill=color, width=2)
        import math
        angle = math.atan2(y2 - y1, x2 - x1)
        size = 11
        for sign in (-1, 1):
            draw.line(
                (x2, y2,
                 x2 - size * math.cos(angle - sign * 0.5),
                 y2 - size * math.sin(angle - sign * 0.5)),
                fill=color, width=2)
        if label:
            text(draw, ((x1 + x2) / 2 + 8, (y1 + y2) / 2 - 18), label, f_small, color, "la")

    arrow(320, 290, 320, 360, "调用")
    arrow(890, 290, 890, 360, "ProjectReference")
    arrow(370, 600, 370, 550, "读取配置")
    arrow(865, 600, 865, 550, "Load / Save")
    arrow(970, 455, 1010, 455)

    # Legend / note
    draw.rounded_rectangle((1080, 600, 1335, 700), radius=10, fill="#F8FAFC", outline="#E2E8F0", width=1)
    text(draw, (1096, 614), "依赖方向：", f_small, "#334155")
    text(draw, (1096, 636), "调用方 → Tetris.Core；", f_small, "#334155")
    text(draw, (1096, 656), "Core 不依赖 Console。", f_small, "#334155")

    text(draw, (70, 772), "技术栈：.NET 8 / C# 12；第三方依赖：无。", f_small, "#6B7280")

    out = out_dir / "architecture.png"
    img.save(out)
    return out


def main() -> int:
    if len(sys.argv) < 2:
        print("用法: python tools/render_screenshots.py <out_dir>")
        return 2

    out_dir = Path(sys.argv[1])
    out_dir.mkdir(parents=True, exist_ok=True)
    print(make_architecture(out_dir))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
