"""把 docs/研究报告.md 排版为《课程设计报告》docx。

- 复用课程设计报告模板的封面表格（标题、成员、学号、分工、贡献比）
- 正文按作业要求的六章结构排版，嵌入架构图与运行截图
- 需要 python-docx 与 Pillow（仅用于验证图片尺寸，实际嵌入由 python-docx 完成）
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

import docx
from docx import Document
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor

ROOT = Path(__file__).resolve().parents[1]
TEMPLATE = ROOT / "课程设计报告模板.docx"
MARKDOWN = ROOT / "docs" / "研究报告.md"
OUTPUT = ROOT / "docs" / "课程设计报告.docx"

CJK_FONT = "宋体"
LATIN_FONT = "Times New Roman"
CODE_FONT = "Consolas"


def set_run_font(run, east=CJK_FONT, latin=LATIN_FONT, size=12, bold=None, color=None):
    run.font.name = latin
    run.font.size = Pt(size)
    if bold is not None:
        run.bold = bold
    if color is not None:
        run.font.color.rgb = RGBColor.from_string(color)
    rpr = run._element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts")
        rpr.append(rfonts)
    rfonts.set(qn("w:eastAsia"), east)
    rfonts.set(qn("w:ascii"), latin)
    rfonts.set(qn("w:hAnsi"), latin)


def ensure_heading_style(document, name, outline_level):
    try:
        style = document.styles[name]
    except KeyError:
        style = document.styles.add_style(name, WD_STYLE_TYPE.PARAGRAPH)
        style.base_style = document.styles["Normal"]
    ppr = style.element.get_or_add_pPr()
    outline = OxmlElement("w:outlineLvl")
    outline.set(qn("w:val"), str(outline_level))
    ppr.append(outline)
    return style


def set_style(style, east=CJK_FONT, latin=LATIN_FONT, size=12, bold=False, color="000000"):
    style.font.name = latin
    style.font.size = Pt(size)
    style.font.bold = bold
    style.font.color.rgb = RGBColor.from_string(color)
    rpr = style.element.get_or_add_rPr()
    rfonts = rpr.find(qn("w:rFonts"))
    if rfonts is None:
        rfonts = OxmlElement("w:rFonts")
        rpr.append(rfonts)
    rfonts.set(qn("w:eastAsia"), east)
    rfonts.set(qn("w:ascii"), latin)
    rfonts.set(qn("w:hAnsi"), latin)


def shade(element, fill):
    ppr = element.get_or_add_pPr() if hasattr(element, "get_or_add_pPr") else element
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), fill)
    ppr.append(shd)


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:color"), "auto")
    shd.set(qn("w:fill"), fill)
    tc_pr.append(shd)


def set_cell_text(cell, text, size=10.5, bold=False, align=WD_ALIGN_PARAGRAPH.CENTER):
    cell.text = ""
    paragraph = cell.paragraphs[0]
    paragraph.alignment = align
    paragraph.paragraph_format.space_after = Pt(0)
    paragraph.paragraph_format.space_before = Pt(0)
    run = paragraph.add_run(text)
    set_run_font(run, size=size, bold=bold)
    cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER


def add_page_number(section):
    footer = section.footer
    footer.is_linked_to_previous = False
    paragraph = footer.paragraphs[0]
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = paragraph.add_run("第 ")
    set_run_font(run, size=10.5)
    fld_begin = OxmlElement("w:fldChar")
    fld_begin.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = "PAGE"
    fld_end = OxmlElement("w:fldChar")
    fld_end.set(qn("w:fldCharType"), "end")
    run2 = paragraph.add_run()
    run2._r.append(fld_begin)
    run2._r.append(instr)
    run2._r.append(fld_end)
    run3 = paragraph.add_run(" 页")
    set_run_font(run3, size=10.5)


def fill_cover(document):
    table = document.tables[0]

    # 删除模板中空白的成员行与“项目简介/详细设计/系统实现/总结”的提示行。
    for index in sorted([5, 6, 7, 8, 9, 10, 11], reverse=True):
        if index < len(table.rows):
            row = table.rows[index]._tr
            row.getparent().remove(row)

    table.alignment = WD_TABLE_ALIGNMENT.CENTER

    set_cell_text(table.cell(1, 0), "课程设计标题", size=10.5)
    set_cell_text(table.cell(1, 1), "基于 .NET 的俄罗斯方块游戏设计与实现", size=14, bold=True)
    set_cell_text(table.cell(2, 0), "小组成员和组名", size=10.5)
    set_cell_text(
        table.cell(2, 1),
        "个人组：申耀杰（55240715）      日期：2026 年 12 月 1 日",
        size=10.5,
    )

    for col in range(4):
        set_cell_text(table.cell(3, col), ["学号", "姓名", "分工", "贡献比（%）"][col], size=10.5, bold=True)
        set_cell_shading(table.cell(3, col), "EAF1FB")

    set_cell_text(table.cell(4, 0), "55240715", size=10.5)
    set_cell_text(table.cell(4, 1), "申耀杰", size=10.5)
    set_cell_text(
        table.cell(4, 2),
        "需求分析、设计、编码、测试、报告",
        size=9.5,
        align=WD_ALIGN_PARAGRAPH.LEFT,
    )
    set_cell_text(table.cell(4, 3), "100", size=10.5)

    document.add_page_break()


def add_title(document):
    paragraph = document.add_paragraph()
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    paragraph.paragraph_format.space_before = Pt(6)
    paragraph.paragraph_format.space_after = Pt(6)
    run = paragraph.add_run("基于 .NET 的俄罗斯方块游戏设计与实现")
    set_run_font(run, size=18, bold=True)

    subtitle = document.add_paragraph()
    subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
    subtitle.paragraph_format.space_after = Pt(12)
    run = subtitle.add_run("——C# 程序设计课程设计报告")
    set_run_font(run, size=12, color="555555")


def add_inline_runs(paragraph, text, size=12):
    """处理 **加粗** 与 `代码` 两种行内格式。"""
    pattern = re.compile(r"(\*\*.+?\*\*|`[^`]+`)")
    pos = 0
    for match in pattern.finditer(text):
        if match.start() > pos:
            run = paragraph.add_run(text[pos:match.start()])
            set_run_font(run, size=size)
        token = match.group(0)
        if token.startswith("**") and token.endswith("**"):
            run = paragraph.add_run(token[2:-2])
            set_run_font(run, size=size, bold=True)
        else:
            run = paragraph.add_run(token[1:-1])
            set_run_font(run, east=CJK_FONT, latin=CODE_FONT, size=size - 1.5)
        pos = match.end()
    if pos < len(text):
        run = paragraph.add_run(text[pos:])
        set_run_font(run, size=size)


def disable_grid_snap(paragraph):
    ppr = paragraph._p.get_or_add_pPr()
    snap = OxmlElement("w:snapToGrid")
    snap.set(qn("w:val"), "0")
    ppr.append(snap)


def add_body_paragraph(document, text):
    paragraph = document.add_paragraph()
    paragraph.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    paragraph.paragraph_format.first_line_indent = Pt(24)
    paragraph.paragraph_format.line_spacing = Pt(18)
    paragraph.paragraph_format.space_before = Pt(0)
    paragraph.paragraph_format.space_after = Pt(0)
    disable_grid_snap(paragraph)
    add_inline_runs(paragraph, text)


def add_heading(document, text, level):
    heading = document.add_heading(text, level=level)
    return heading


def add_code_block(document, code):
    for line in code.rstrip("\n").splitlines():
        paragraph = document.add_paragraph()
        paragraph.paragraph_format.left_indent = Inches(0.25)
        paragraph.paragraph_format.space_after = Pt(0)
        paragraph.paragraph_format.line_spacing = 1.0
        shade(paragraph._p, "F2F4F8")
        run = paragraph.add_run(line if line else " ")
        set_run_font(run, east=CJK_FONT, latin=CODE_FONT, size=9)


def add_image(document, src: Path, caption: str):
    if not src.exists():
        raise FileNotFoundError(f"缺少插图：{src}")
    paragraph = document.add_paragraph()
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    paragraph.paragraph_format.line_spacing = 1.0
    paragraph.paragraph_format.space_before = Pt(6)
    paragraph.paragraph_format.space_after = Pt(0)
    disable_grid_snap(paragraph)
    run = paragraph.add_run()
    run.add_picture(str(src), width=Inches(5.6))

    caption_paragraph = document.add_paragraph()
    caption_paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    caption_paragraph.paragraph_format.space_after = Pt(8)
    run = caption_paragraph.add_run(caption)
    set_run_font(run, size=10.5, color="555555")


def add_table(document, rows):
    if len(rows) < 2:
        return
    caption = document.add_paragraph()
    caption.alignment = WD_ALIGN_PARAGRAPH.CENTER
    caption.paragraph_format.space_before = Pt(6)
    run = caption.add_run("表 4-1  性能与量化数据")
    set_run_font(run, size=10.5, bold=True)

    column_count = len(rows[0])
    table = document.add_table(rows=len(rows), cols=column_count)
    table.style = "Table Grid"
    table.alignment = WD_TABLE_ALIGNMENT.CENTER

    for r, row in enumerate(rows):
        for c in range(column_count):
            value = row[c] if c < len(row) else ""
            cell = table.cell(r, c)
            cell.text = ""
            paragraph = cell.paragraphs[0]
            paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER if c == 0 else WD_ALIGN_PARAGRAPH.LEFT
            paragraph.paragraph_format.space_after = Pt(0)
            run = paragraph.add_run(value)
            set_run_font(run, size=10, bold=(r == 0))
            if r == 0:
                set_cell_shading(cell, "EAF1FB")
    document.add_paragraph().paragraph_format.space_after = Pt(2)


def add_list_item(document, text, numbered=None):
    paragraph = document.add_paragraph()
    paragraph.alignment = WD_ALIGN_PARAGRAPH.LEFT
    paragraph.paragraph_format.left_indent = Inches(0.35)
    paragraph.paragraph_format.first_line_indent = Inches(-0.2)
    paragraph.paragraph_format.line_spacing = Pt(18)
    disable_grid_snap(paragraph)
    prefix = f"{numbered}. " if numbered is not None else "• "
    run = paragraph.add_run(prefix)
    set_run_font(run, size=12)
    add_inline_runs(paragraph, text)


def parse_markdown(document, markdown: str):
    lines = markdown.splitlines()
    index = 0
    paragraph_buffer: list[str] = []
    table_buffer: list[list[str]] = []

    def flush_paragraph():
        nonlocal paragraph_buffer
        if paragraph_buffer:
            add_body_paragraph(document, "".join(paragraph_buffer))
            paragraph_buffer = []

    def flush_table():
        nonlocal table_buffer
        if table_buffer:
            add_table(document, table_buffer)
            table_buffer = []

    while index < len(lines):
        line = lines[index].rstrip()
        stripped = line.strip()

        if stripped.startswith("```"):
            flush_paragraph()
            flush_table()
            index += 1
            code_lines = []
            while index < len(lines) and not lines[index].strip().startswith("```"):
                code_lines.append(lines[index])
                index += 1
            add_code_block(document, "\n".join(code_lines))
            index += 1
            continue

        if stripped.startswith("|"):
            flush_paragraph()
            cells = [cell.strip() for cell in stripped.strip("|").split("|")]
            if not all(re.fullmatch(r":?-{3,}:?", cell) for cell in cells):
                table_buffer.append(cells)
            index += 1
            continue

        flush_table()

        if not stripped:
            flush_paragraph()
            index += 1
            continue

        image = re.fullmatch(r"!\[([^\]]*)\]\(([^)]+)\)", stripped)
        if image:
            flush_paragraph()
            caption, src = image.group(1), image.group(2)
            add_image(document, (ROOT / "docs" / src).resolve(), caption)
            index += 1
            continue

        if stripped.startswith("## "):
            flush_paragraph()
            add_heading(document, stripped[3:].strip(), level=1)
            index += 1
            continue

        if stripped.startswith("### "):
            flush_paragraph()
            add_heading(document, stripped[4:].strip(), level=2)
            index += 1
            continue

        if stripped.startswith("# "):
            index += 1
            continue

        if stripped.startswith("- "):
            flush_paragraph()
            add_list_item(document, stripped[2:].strip())
            index += 1
            continue

        numbered = re.match(r"^(\d+)\.\s+(.*)$", stripped)
        if numbered:
            flush_paragraph()
            add_list_item(document, numbered.group(2), int(numbered.group(1)))
            index += 1
            continue

        paragraph_buffer.append(stripped)
        index += 1

    flush_paragraph()
    flush_table()


def main() -> int:
    if not TEMPLATE.exists():
        print(f"模板不存在：{TEMPLATE}")
        return 1
    if not MARKDOWN.exists():
        print(f"Markdown 不存在：{MARKDOWN}")
        return 1

    document = Document(str(TEMPLATE))

    # 页面与正文样式
    section = document.sections[0]
    section.page_width = Inches(8.27)
    section.page_height = Inches(11.69)
    section.left_margin = Inches(1.1)
    section.right_margin = Inches(1.1)
    section.top_margin = Inches(1.0)
    section.bottom_margin = Inches(1.0)

    set_style(document.styles["Normal"], size=12)
    normal = document.styles["Normal"]
    normal.paragraph_format.line_spacing = Pt(18)
    normal.paragraph_format.space_after = Pt(0)

    heading1 = ensure_heading_style(document, "Heading 1", 0)
    heading2 = ensure_heading_style(document, "Heading 2", 1)
    set_style(heading1, east="黑体", size=16, bold=True, color="111827")
    set_style(heading2, east="黑体", size=13.5, bold=True, color="1F2937")
    for style in (heading1, heading2):
        style.paragraph_format.space_before = Pt(10)
        style.paragraph_format.space_after = Pt(4)
        style.paragraph_format.keep_with_next = True

    fill_cover(document)
    add_title(document)

    add_page_number(section)

    markdown = MARKDOWN.read_text(encoding="utf-8")
    parse_markdown(document, markdown)

    document.core_properties.title = "基于 .NET 的俄罗斯方块游戏设计与实现"
    document.core_properties.author = "申耀杰"
    document.core_properties.subject = "C# 程序设计课程设计报告"

    document.save(str(OUTPUT))
    print(f"已生成：{OUTPUT}")

    # 自检：统计正文中文字符数（不含代码块）
    text = "\n".join(p.text for p in document.paragraphs)
    print(f"段落数：{len(document.paragraphs)}，字符数（含空格）：{len(text)}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
