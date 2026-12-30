"""文档类控件：ElMarkdown（Markdown 渲染 / 流式展示）与 ElRichText（富文本编辑器）。

ElMarkdown 内置轻量 Markdown → HTML 转换（只依赖标准库），并用无边框透明
``QTextBrowser`` 渲染；ElRichText 由自绘外壳 / 工具栏 + 内嵌 ``QTextEdit`` 组成。
两者颜色与尺寸全部来自当前主题令牌。
"""

from __future__ import annotations

import html
import re
from string import Template

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt, QTimer, QUrl
from PySide6.QtGui import (
    QFont,
    QFontMetricsF,
    QPalette,
    QPainter,
    QPen,
    QTextCharFormat,
    QTextCursor,
    QTextListFormat,
)
from PySide6.QtWidgets import (
    QApplication,
    QFrame,
    QSizePolicy,
    QTextBrowser,
    QTextEdit,
)

from .._signal import ElSignal
from ..icons import ElIcons
from ..painting import draw_text, paint_box, rounded_path, to_qcolor
from ..widget_base import ElWidget

__all__ = ["ElMarkdown", "ElRichText", "markdown_to_html"]


# ── Markdown → HTML ─────────────────────────────────────────────────────────

_URL_SAFE_RE = re.compile(r"^\s*javascript:", re.IGNORECASE)
_INLINE_RE = re.compile(r"(`[^`\n]+`|!\[[^\]]*\]\([^)\s]+(?:\s+\"[^\"]*\")?\)|\[[^\]]+\]\([^)\s]+(?:\s+\"[^\"]*\")?\))")
_CSS_TEMPLATE = Template(
    """
body { color: $regular; font-family: $font_family; margin: 0; padding: 0; line-height: 1.6; }
h1, h2, h3, h4, h5, h6 { color: $text; margin: 0.8em 0 0.4em 0; font-weight: 600; line-height: 1.35; }
h1 { font-size: 1.75em; }
h2 { font-size: 1.5em; }
h3 { font-size: 1.3em; }
h4 { font-size: 1.15em; }
h5 { font-size: 1.05em; }
h6 { font-size: 1em; }
p { margin: 0 0 0.6em 0; color: $regular; }
a { color: $link; text-decoration: none; }
code { font-family: $mono_family; background-color: $code_bg; color: $code_fg; padding: 0.1em 0.3em; border-radius: $radius; font-size: 0.92em; }
pre { background-color: $pre_bg; border: $border_width solid $border; border-radius: $radius; padding: 0.6em 0.8em; margin: 0.6em 0; white-space: pre-wrap; }
pre code { background-color: transparent; padding: 0; font-size: 0.95em; }
blockquote { margin: 0.6em 0; padding: 0.2em 0.8em; border-left: 3px solid $border; color: $quote; }
ul, ol { margin: 0.4em 0; padding-left: 1.6em; color: $regular; }
li { margin: 0.2em 0; }
hr { border: none; border-top: $border_width solid $border; margin: 0.8em 0; }
table { border-collapse: collapse; margin: 0.6em 0; }
th, td { border: $border_width solid $border; padding: 0.25em 0.5em; color: $regular; }
th { background-color: $table_header; color: $text; font-weight: 600; }
img { max-width: 100%; }
span.el-cursor { color: $link; }
a.el-md-image { color: $link; }
"""
)


def _safe_url(url: str) -> str:
    raw = str(url or "").strip()
    if _URL_SAFE_RE.match(raw):
        raw = "#"
    return html.escape(raw, quote=True)


def _split_table_row(line: str) -> list[str]:
    text = line.strip()
    if text.startswith("|"):
        text = text[1:]
    if text.endswith("|"):
        text = text[:-1]
    return [cell.strip() for cell in text.split("|")]


def _is_table_separator(line: str) -> bool:
    if "|" not in line:
        return False
    cells = _split_table_row(line)
    if not cells:
        return False
    return all(re.fullmatch(r":?-{1,}:?", cell) for cell in cells)


def _inline_markup(text: str) -> str:
    """把行内 Markdown（代码 / 图片 / 链接 / 粗斜体 / 删除线）转换为 HTML。"""
    stash: list[str] = []

    def add(fragment: str) -> str:
        stash.append(fragment)
        return f"\x00{len(stash) - 1}\x00"

    def code_repl(match: re.Match) -> str:
        return add(f"<code>{html.escape(match.group(1), quote=False)}</code>")

    raw = re.sub(r"`([^`\n]+)`", code_repl, str(text))

    def image_repl(match: re.Match) -> str:
        alt = match.group(1)
        label_text = f"[image: {alt}]" if alt else "[image]"
        label = html.escape(label_text, quote=False)
        src = _safe_url(match.group(2))
        return add(f'<a href="{src}" class="el-md-image">{label}</a>')

    raw = re.sub(r"!\[([^\]]*)\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)", image_repl, raw)

    def link_repl(match: re.Match) -> str:
        label = html.escape(match.group(1), quote=False)
        href = _safe_url(match.group(2))
        return add(f'<a href="{href}">{label}</a>')

    raw = re.sub(r"\[([^\]]+)\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)", link_repl, raw)

    escaped = html.escape(raw, quote=False)
    escaped = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", escaped)
    escaped = re.sub(r"__(.+?)__", r"<strong>\1</strong>", escaped)
    escaped = re.sub(r"~~(.+?)~~", r"<del>\1</del>", escaped)
    escaped = re.sub(r"(?<!\*)\*([^*\n]+?)\*(?!\*)", r"<em>\1</em>", escaped)
    escaped = re.sub(r"(?<![\w_])_([^_\n]+?)_(?![\w_])", r"<em>\1</em>", escaped)

    for _ in range(len(stash) + 1):
        restored = re.sub(
            r"\x00(\d+)\x00",
            lambda m: stash[int(m.group(1))] if 0 <= int(m.group(1)) < len(stash) else "",
            escaped,
        )
        if restored == escaped:
            break
        escaped = restored
    return escaped


def _markdown_css(colors: dict) -> str:
    """根据当前主题颜色构造 Markdown 样式表。"""
    text = str(colors.get("text", "inherit"))
    regular = str(colors.get("text_regular", text))
    secondary = str(colors.get("text_secondary", regular))
    link = str(colors.get("link", regular))
    code_bg = str(colors.get("code_bg", "transparent"))
    code_fg = str(colors.get("code_fg", regular))
    pre_bg = str(colors.get("pre_bg", code_bg))
    border = str(colors.get("border", "transparent"))
    table_header = str(colors.get("table_header", code_bg))
    quote = str(colors.get("quote", secondary))
    font_family = str(colors.get("font_family", "sans-serif"))
    mono_family = str(colors.get("mono_family", "monospace"))
    radius = str(colors.get("radius", "0"))
    border_width = str(colors.get("border_width", "0"))
    css = _CSS_TEMPLATE.substitute(
        text=text,
        regular=regular,
        secondary=secondary,
        link=link,
        code_bg=code_bg,
        code_fg=code_fg,
        pre_bg=pre_bg,
        border=border,
        table_header=table_header,
        quote=quote,
        font_family=font_family,
        mono_family=mono_family,
        radius=radius,
        border_width=border_width,
    )
    font_size = colors.get("font_size")
    if font_size:
        css = f"body {{ font-size: {font_size}; }}\n" + css
    return css


def markdown_to_html(text: str, colors: dict | None = None) -> str:
    """把 Markdown 文本转换为完整 HTML 文档字符串。

    ``colors`` 提供主题颜色映射（键：``text`` / ``text_regular`` /
    ``text_secondary`` / ``link`` / ``code_bg`` / ``code_fg`` / ``pre_bg`` /
    ``border`` / ``table_header`` / ``quote``，可选 ``font_size`` /
    ``font_family`` / ``mono_family`` / ``radius`` / ``border_width``）。
    所有文本均做 HTML 转义，链接拒绝 ``javascript:`` 协议。
    """
    palette = dict(colors or {})
    source = str(text or "").replace("\r\n", "\n").replace("\r", "\n")
    lines = source.split("\n")
    parts: list[str] = []
    paragraph: list[str] = []
    list_kind: str | None = None
    list_items: list[str] = []
    quote_lines: list[str] = []

    def flush_paragraph() -> None:
        nonlocal paragraph
        if paragraph:
            content = "<br/>".join(_inline_markup(line) for line in paragraph)
            parts.append(f"<p>{content}</p>")
            paragraph = []

    def flush_list() -> None:
        nonlocal list_kind, list_items
        if list_kind and list_items:
            items_html = "".join(f"<li>{_inline_markup(item)}</li>" for item in list_items)
            parts.append(f"<{list_kind}>{items_html}</{list_kind}>")
        list_kind = None
        list_items = []

    def flush_quote() -> None:
        nonlocal quote_lines
        if quote_lines:
            content = "<br/>".join(_inline_markup(line) for line in quote_lines)
            parts.append(f"<blockquote>{content}</blockquote>")
            quote_lines = []

    def flush_all() -> None:
        flush_paragraph()
        flush_list()
        flush_quote()

    index = 0
    total = len(lines)
    while index < total:
        line = lines[index]
        stripped = line.strip()

        # 围栏代码块
        if stripped.startswith("```"):
            flush_all()
            language = stripped[3:].strip()
            code_lines: list[str] = []
            index += 1
            while index < total and not lines[index].strip().startswith("```"):
                code_lines.append(lines[index])
                index += 1
            index += 1
            code_html = html.escape("\n".join(code_lines), quote=False)
            class_attr = f' class="language-{html.escape(language, quote=True)}"' if language else ""
            parts.append(f"<pre><code{class_attr}>{code_html}</code></pre>")
            continue

        # 标题
        heading = re.match(r"^(#{1,6})\s+(.*)$", stripped)
        if heading:
            flush_all()
            level = len(heading.group(1))
            title = heading.group(2).strip().rstrip("#").strip()
            parts.append(f"<h{level}>{_inline_markup(title)}</h{level}>")
            index += 1
            continue

        # 水平线
        if re.fullmatch(r"(?:-{3,}|\*{3,}|_{3,})", stripped.replace(" ", "")):
            flush_all()
            parts.append("<hr/>")
            index += 1
            continue

        # 空行：结束当前块
        if not stripped:
            flush_all()
            index += 1
            continue

        # 引用
        if stripped.startswith(">"):
            flush_paragraph()
            flush_list()
            quote_lines.append(re.sub(r"^>\s?", "", stripped))
            index += 1
            continue
        flush_quote()

        # 表格（表头行 + 分隔行）
        if "|" in stripped and index + 1 < total and _is_table_separator(lines[index + 1]):
            flush_all()
            headers = _split_table_row(stripped)
            index += 2
            rows: list[list[str]] = []
            while index < total and lines[index].strip() and "|" in lines[index]:
                rows.append(_split_table_row(lines[index].strip()))
                index += 1
            head_cells = "".join(f"<th>{_inline_markup(cell)}</th>" for cell in headers)
            body_html = []
            for row in rows:
                padded = row + [""] * max(0, len(headers) - len(row))
                cells = "".join(f"<td>{_inline_markup(cell)}</td>" for cell in padded[: len(headers)])
                body_html.append(f"<tr>{cells}</tr>")
            parts.append(f"<table><thead><tr>{head_cells}</tr></thead><tbody>{''.join(body_html)}</tbody></table>")
            continue

        # 列表
        unordered = re.match(r"^\s*[-*+]\s+(.*)$", line)
        ordered = re.match(r"^\s*\d+[.)]\s+(.*)$", line)
        if unordered or ordered:
            flush_paragraph()
            flush_quote()
            kind = "ul" if unordered else "ol"
            if list_kind is not None and list_kind != kind:
                flush_list()
            list_kind = kind
            list_items.append((unordered or ordered).group(1).strip())
            index += 1
            continue
        flush_list()

        # 普通段落文本
        paragraph.append(stripped)
        index += 1

    flush_all()
    body_html = "\n".join(parts)
    css = _markdown_css(palette)
    return (
        '<!DOCTYPE html><html><head><meta charset="utf-8"/><style>'
        + css
        + "</style></head><body>"
        + body_html
        + "</body></html>"
    )


def _normalize_thickness(value, fallback) -> tuple[float, float, float, float]:
    """把数值 / 1·2·4 元组归一化为 (left, top, right, bottom)。"""
    if value is None:
        return (float(fallback[0]), float(fallback[1]), float(fallback[2]), float(fallback[3]))
    if isinstance(value, (int, float)) and not isinstance(value, bool):
        number = float(value)
        return (number, number, number, number)
    if isinstance(value, (tuple, list)):
        parts = [float(item) for item in value]
        if len(parts) == 1:
            return (parts[0], parts[0], parts[0], parts[0])
        if len(parts) == 2:
            return (parts[0], parts[1], parts[0], parts[1])
        if len(parts) == 4:
            return (parts[0], parts[1], parts[2], parts[3])
    return (float(fallback[0]), float(fallback[1]), float(fallback[2]), float(fallback[3]))


class ElMarkdown(ElWidget):
    """Markdown 渲染 / 流式展示控件（对应 WPF ``ElMarkdown``）。

    支持常用 Markdown 语法（标题、段落、粗斜体、行内代码、代码块、列表、引用、
    水平线、链接、表格、图片占位）；``append_text`` 用于流式追加内容，
    ``streaming=True`` 时末尾显示光标。``export_html()`` 返回当前渲染用 HTML。
    """

    def __init__(
        self,
        text: str = "",
        *,
        font_size: float | None = None,
        padding=None,
        streaming: bool = False,
        show_toolbar: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.link_clicked = ElSignal()
        self.copied = ElSignal()
        self._text = str(text or "")
        self._font_size = None if font_size is None else float(font_size)
        self._padding_override = None
        if padding is not None:
            self._padding_override = _normalize_thickness(padding, self.token("ElMarkdownPadding"))
        self._streaming = bool(streaming)
        self._show_toolbar = bool(show_toolbar)
        self._hover_copy = False
        self._copy_rect = QRectF()
        self._copied_recently = False
        self._copied_timer = QTimer(self)
        self._copied_timer.setSingleShot(True)
        self._copied_timer.setInterval(1200)
        self._copied_timer.timeout.connect(self._clear_copied)

        self._browser = QTextBrowser(self)
        self._browser.setFrameShape(QFrame.Shape.NoFrame)
        self._browser.setOpenLinks(False)
        self._browser.setOpenExternalLinks(False)
        self._browser.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self._browser.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAsNeeded)
        self._browser.setStyleSheet("QTextBrowser { background: transparent; border: none; }")
        self._browser.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground, True)
        self._browser.viewport().setAutoFillBackground(False)
        self._browser.anchorClicked.connect(self._on_anchor_clicked)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self.setMinimumHeight(int(round(float(self.token("ElControlHeightDefault")) * 3.0)))
        self._apply_browser_palette()
        self._render()

    # -- 属性与数据 -------------------------------------------------------
    @property
    def text(self) -> str:
        return self._text

    @text.setter
    def text(self, value: str) -> None:
        self.set_markdown(value)

    markdown = text

    @property
    def streaming(self) -> bool:
        return self._streaming

    @streaming.setter
    def streaming(self, flag: bool) -> None:
        flag = bool(flag)
        if flag != self._streaming:
            self._streaming = flag
            self._render()

    @property
    def show_toolbar(self) -> bool:
        return self._show_toolbar

    @show_toolbar.setter
    def show_toolbar(self, flag: bool) -> None:
        self._show_toolbar = bool(flag)
        self._layout_browser()
        self._refresh()

    @property
    def font_size(self) -> float:
        return float(self._font_size) if self._font_size is not None else float(self.token("ElMarkdownFontSize"))

    @font_size.setter
    def font_size(self, value: float | None) -> None:
        self._font_size = None if value is None else float(value)
        self._render()

    def set_markdown(self, text: str) -> None:
        """设置 Markdown 文本并重新渲染。"""
        self._text = str(text or "")
        self._render()

    def append_text(self, chunk: str) -> None:
        """流式追加一段 Markdown 文本并刷新（末尾自动显示光标）。"""
        self._text += str(chunk or "")
        self._render()

    def clear(self) -> None:
        """清空内容。"""
        self._text = ""
        self._render()

    def export_html(self) -> str:
        """返回当前内容生成的完整 HTML 字符串。"""
        return markdown_to_html(self._text, self._colors())

    # -- 主题 -------------------------------------------------------------
    def _colors(self) -> dict:
        mono_family = str(self.token("ElFontFamilyMono"))
        return {
            "text": self.color("TextPrimary").to_hex(),
            "text_regular": self.color("TextRegular").to_hex(),
            "text_secondary": self.color("TextSecondary").to_hex(),
            "link": self.color("Primary").to_hex(),
            "code_bg": self.color("FillLight").to_hex(),
            "code_fg": self.color("TextRegular").to_hex(),
            "pre_bg": self.color("FillLight").to_hex(),
            "border": self.color("BorderLight").to_hex(),
            "table_header": self.color("Fill").to_hex(),
            "quote": self.color("TextSecondary").to_hex(),
            "font_size": f"{self.font_size:g}px",
            "font_family": str(self.token("ElFontFamily")),
            "mono_family": mono_family,
            "radius": f"{float(self.token('ElCornerRadiusBase')):g}px",
            "border_width": f"{float(self.token('ElMarkdownBorderWidth')[0]):g}px",
        }

    def _apply_browser_palette(self) -> None:
        palette = self._browser.palette()
        palette.setColor(QPalette.ColorRole.Base, Qt.GlobalColor.transparent)
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        palette.setColor(QPalette.ColorRole.Link, to_qcolor(self.color("Primary")))
        self._browser.setPalette(palette)
        self._browser.viewport().setAutoFillBackground(False)

    def _render(self) -> None:
        colors = self._colors()
        html_text = markdown_to_html(self._text, colors)
        if self._streaming:
            html_text = html_text.replace(
                "</body>", '<span class="el-cursor">\u258c</span></body>'
            )
        self._browser.document().setDefaultStyleSheet(_markdown_css(colors))
        self._browser.setHtml(html_text)
        self._layout_browser()
        self.update()

    def _on_theme_changed(self) -> None:
        self._apply_browser_palette()
        self._render()
        super()._on_theme_changed()

    # -- 布局 / 绘制 -------------------------------------------------------
    def _padding(self) -> tuple[float, float, float, float]:
        if self._padding_override is not None:
            return self._padding_override
        pad = self.token("ElMarkdownPadding")
        return (float(pad[0]), float(pad[1]), float(pad[2]), float(pad[3]))

    def _toolbar_height(self) -> float:
        font = self.make_font("ElMarkdownFontSize", 400)
        metrics = QFontMetricsF(font)
        spacing = float(self.token("ElSpacingXs"))
        return metrics.height() + spacing * 2.0

    def _copy_button_rect(self, toolbar_rect: QRectF) -> QRectF:
        font = self.make_font("ElMarkdownFontSize", 400)
        metrics = QFontMetricsF(font)
        text = self.locale().text("el.common.copy", "复制") if not self._copied_recently else self.locale().text("ai.markdown.copied", "已复制")
        pad = self.token("ElMarkdownToolbarButtonPadding")
        icon = float(self.token("ElMarkdownFontSize"))
        gap = float(self.token("ElSpacingXs"))
        width = float(pad[0]) + icon + gap + metrics.horizontalAdvance(text) + float(pad[2])
        height = metrics.height() + float(self.token("ElSpacingXs"))
        rect = QRectF(toolbar_rect.right() - width, toolbar_rect.center().y() - height / 2.0, width, height)
        return rect

    def _layout_browser(self) -> None:
        rect = QRectF(self.rect())
        pad = self._padding()
        content = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        if content.width() <= 0 or content.height() <= 0:
            self._browser.setGeometry(0, 0, 1, 1)
            return
        top = content.top()
        if self._show_toolbar:
            toolbar_h = self._toolbar_height()
            toolbar_rect = QRectF(content.left(), top, content.width(), toolbar_h)
            self._copy_rect = self._copy_button_rect(toolbar_rect)
            top += toolbar_h
        else:
            self._copy_rect = QRectF()
        browser_rect = QRectF(content.left(), top, content.width(), max(1.0, content.bottom() - top))
        self._browser.setGeometry(
            int(round(browser_rect.left())),
            int(round(browser_rect.top())),
            max(1, int(round(browser_rect.width()))),
            max(1, int(round(browser_rect.height()))),
        )

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_browser()

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        border_w = float(self.token("ElMarkdownBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_w,
            radius=float(self.token("ElCornerRadiusBase")),
        )
        if not self._show_toolbar:
            self._copy_rect = QRectF()
            return
        pad = self._padding()
        toolbar_rect = QRectF(
            rect.left() + pad[0],
            rect.top() + pad[1],
            max(0.0, rect.width() - pad[0] - pad[2]),
            self._toolbar_height(),
        )
        self._copy_rect = self._copy_button_rect(toolbar_rect)
        if self._hover_copy:
            paint_box(
                painter,
                self._copy_rect,
                bg=self.color("FillLight"),
                radius=float(self.token("ElCornerRadiusBase")),
            )
        font = self.make_font("ElMarkdownFontSize", 400)
        metrics = QFontMetricsF(font)
        color = self.color("Primary" if self._hover_copy or self._copied_recently else "TextRegular")
        icon = float(self.token("ElMarkdownFontSize"))
        gap = float(self.token("ElSpacingXs"))
        icon_rect = QRectF(
            self._copy_rect.left() + float(self.token("ElMarkdownToolbarButtonPadding")[0]),
            self._copy_rect.center().y() - icon / 2.0,
            icon,
            icon,
        )
        ElIcons.paint(painter, icon_rect, "check" if self._copied_recently else "copy-document", color)
        text = self.locale().text("el.common.copy", "复制") if not self._copied_recently else self.locale().text("ai.markdown.copied", "已复制")
        draw_text(
            painter,
            QRectF(icon_rect.right() + gap, self._copy_rect.top(), max(0.0, self._copy_rect.right() - icon_rect.right() - gap), self._copy_rect.height()),
            text,
            font,
            color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
        )
        # 工具栏底部分隔线
        thickness = float(self.token("ElMarkdownToolbarBorderThickness")[3])
        if thickness > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(thickness)
            painter.setPen(pen)
            y = toolbar_rect.bottom() - thickness / 2.0
            painter.drawLine(QPointF(toolbar_rect.left(), y), QPointF(toolbar_rect.right(), y))

    def _clear_copied(self) -> None:
        self._copied_recently = False
        self.update()

    def copy_markdown(self) -> None:
        """复制当前 Markdown 原文到系统剪贴板。"""
        clipboard = QApplication.clipboard()
        if clipboard is not None:
            clipboard.setText(self._text)
        self._copied_recently = True
        self._copied_timer.start()
        self.copied.emit()
        self.update()

    def _on_anchor_clicked(self, url: QUrl) -> None:
        self.link_clicked.emit(url.toString())

    # -- 交互 -------------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        over = self._show_toolbar and self._copy_rect.contains(event.position())
        if over != self._hover_copy:
            self._hover_copy = over
            self.setCursor(Qt.CursorShape.PointingHandCursor if over else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if (
            event.button() == Qt.MouseButton.LeftButton
            and self._show_toolbar
            and self._copy_rect.contains(event.position())
        ):
            self.copy_markdown()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_copy:
            self._hover_copy = False
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightDefault")) * 15.0
        height = float(self.token("ElControlHeightDefault")) * 10.0
        return QSize(max(1, int(round(width))), max(1, int(round(height))))


# ── 富文本编辑器 ─────────────────────────────────────────────────────────────

_RICH_ACTIONS = (
    ("bold", "B", None),
    ("italic", "I", None),
    ("underline", "U", None),
    ("heading", "H", None),
    ("ul", "", "list"),
    ("ol", "1.", None),
    ("clear", "", "refresh-left"),
)


class ElRichText(ElWidget):
    """富文本编辑器（对应 WPF ``ElRichText``）。

    自绘外壳与顶部工具栏（加粗 / 斜体 / 下划线 / 标题 / 无序列表 / 有序列表 /
    清除格式），内嵌无边框 ``QTextEdit`` 承载富文本内容；支持 ``html`` / ``text``
    读写与编程式格式设置。
    """

    def __init__(
        self,
        html: str = "",
        *,
        placeholder: str = "",
        min_height: float | None = None,
        toolbar: bool = True,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._placeholder = str(placeholder or "")
        self._min_height = None if min_height is None else float(min_height)
        self._toolbar = bool(toolbar)
        self._hover_button: str | None = None
        self._focused = False
        self._button_rects: dict[str, QRectF] = {}
        self._active = {
            "bold": False,
            "italic": False,
            "underline": False,
            "heading": False,
            "ul": False,
            "ol": False,
        }
        self._edit = QTextEdit(self)
        self._edit.setFrameShape(QFrame.Shape.NoFrame)
        self._edit.setAcceptRichText(True)
        self._edit.setPlaceholderText(self._placeholder)
        self._edit.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAsNeeded)
        self._edit.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self._edit.installEventFilter(self)
        self._edit.textChanged.connect(self._on_text_changed)
        self._edit.currentCharFormatChanged.connect(self._on_format_changed)
        self._edit.cursorPositionChanged.connect(self._sync_active_from_cursor)
        if html:
            self._edit.setHtml(str(html))
        self.setMouseTracking(True)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self._apply_editor_style()
        self._layout_children()

    # -- 属性与内容 -------------------------------------------------------
    @property
    def html(self) -> str:
        """当前富文本内容的 HTML。"""
        return self._edit.toHtml()

    @html.setter
    def html(self, value: str) -> None:
        self.set_html(value)

    @property
    def text(self) -> str:
        """当前内容的纯文本。"""
        return self._edit.toPlainText()

    @text.setter
    def text(self, value: str) -> None:
        self._edit.setPlainText(str(value or ""))

    @property
    def plain_text(self) -> str:
        """当前内容的纯文本（只读别名）。"""
        return self._edit.toPlainText()

    @property
    def placeholder(self) -> str:
        return self._placeholder

    @placeholder.setter
    def placeholder(self, value: str) -> None:
        self._placeholder = str(value or "")
        self._edit.setPlaceholderText(self._placeholder)
        self.update()

    @property
    def toolbar(self) -> bool:
        return self._toolbar

    @toolbar.setter
    def toolbar(self, flag: bool) -> None:
        self._toolbar = bool(flag)
        self._layout_children()
        self._refresh()

    def set_html(self, html_text: str) -> None:
        """设置富文本 HTML 内容。"""
        self._edit.setHtml(str(html_text or ""))
        self._sync_active_from_cursor()

    def set_text(self, text: str) -> None:
        """设置纯文本内容。"""
        self._edit.setPlainText(str(text or ""))

    def clear(self) -> None:
        """清空编辑器内容。"""
        self._edit.clear()
        self._sync_active_from_cursor()

    def _on_text_changed(self) -> None:
        self.changed.emit()

    # -- 样式与布局 -------------------------------------------------------
    def _apply_editor_style(self) -> None:
        font = self.make_font(
            "ElRichTextContentFontSize",
            400,
            family_token="ElFontFamily",
        )
        self._edit.setFont(font)
        self._edit.document().setDocumentMargin(0.0)
        sheet = (
            "QTextEdit {"
            " background: transparent;"
            " border: none;"
            f" color: {self.color('TextRegular').to_hex()};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
            "}"
        )
        self._edit.setStyleSheet(sheet)
        palette = self._edit.palette()
        palette.setColor(QPalette.ColorRole.Base, Qt.GlobalColor.transparent)
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(self.color("TextRegular")))
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        self._edit.setPalette(palette)
        self._edit.viewport().setAutoFillBackground(False)
        self._edit.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAsNeeded)

    def _to_margins(self, values) -> tuple[float, float, float, float]:
        return (
            float(values[0]),
            float(values[1]),
            float(values[2]),
            float(values[3]),
        )

    def _toolbar_height(self) -> float:
        if not self._toolbar:
            return 0.0
        pad = self._to_margins(self.token("ElRichTextToolbarPadding"))
        margin = self._to_margins(self.token("ElRichTextToolbarButtonMargin"))
        size = float(self.token("ElRichTextToolbarButtonSize"))
        return pad[1] + pad[3] + margin[1] + margin[3] + size

    def _build_button_rects(self) -> dict[str, QRectF]:
        if not self._toolbar:
            return {}
        rect = QRectF(self.rect())
        bw = float(self.token("ElRichTextBorderWidth")[0])
        inner = rect.adjusted(bw, bw, -bw, -bw)
        toolbar_h = self._toolbar_height()
        pad = self._to_margins(self.token("ElRichTextToolbarPadding"))
        margin = self._to_margins(self.token("ElRichTextToolbarButtonMargin"))
        size = float(self.token("ElRichTextToolbarButtonSize"))
        x = inner.left() + pad[0]
        center_y = inner.top() + toolbar_h / 2.0
        rects: dict[str, QRectF] = {}
        for action_id, _label, _icon in _RICH_ACTIONS:
            rects[action_id] = QRectF(
                x + margin[0],
                center_y - size / 2.0,
                size,
                size,
            )
            x += margin[0] + size + margin[2]
        return rects

    def _layout_children(self) -> None:
        rect = QRectF(self.rect())
        bw = float(self.token("ElRichTextBorderWidth")[0])
        inner = rect.adjusted(bw, bw, -bw, -bw)
        content_pad = self._to_margins(self.token("ElRichTextContentPadding"))
        toolbar_h = self._toolbar_height()
        left = inner.left() + content_pad[0]
        top = inner.top() + toolbar_h + content_pad[1]
        width = max(1.0, inner.width() - content_pad[0] - content_pad[2])
        height = max(1.0, inner.height() - toolbar_h - content_pad[1] - content_pad[3])
        self._edit.setGeometry(
            int(round(left)),
            int(round(top)),
            int(round(width)),
            int(round(height)),
        )

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_children()

    def _on_theme_changed(self) -> None:
        self._apply_editor_style()
        super()._on_theme_changed()

    # -- 尺寸 -------------------------------------------------------------
    def _base_height(self) -> float:
        if self._min_height is not None:
            return self._min_height
        return float(self.token("ElRichTextMinHeight"))

    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightDefault")) * 15.0
        bw = float(self.token("ElRichTextBorderWidth")[0]) * 2.0
        pad = self._to_margins(self.token("ElRichTextContentPadding"))
        height = self._base_height() + bw + pad[1] + pad[3] + self._toolbar_height()
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightDefault")) * 5.0
        bw = float(self.token("ElRichTextBorderWidth")[0]) * 2.0
        pad = self._to_margins(self.token("ElRichTextContentPadding"))
        line_h = QFontMetricsF(self.make_font("ElRichTextContentFontSize", 400)).height()
        height = line_h + bw + pad[1] + pad[3] + self._toolbar_height()
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        bw = float(self.token("ElRichTextBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("Primary" if self._focused else "BorderLight"),
            border_width=bw,
            radius=float(self.token("ElCornerRadiusBase")),
        )
        if not self._toolbar:
            self._button_rects = {}
            return
        self._button_rects = self._build_button_rects()
        inner = rect.adjusted(bw, bw, -bw, -bw)
        toolbar_h = self._toolbar_height()
        toolbar_rect = QRectF(inner.left(), inner.top(), inner.width(), toolbar_h)
        painter.save()
        painter.setClipPath(rounded_path(inner, max(0.0, float(self.token("ElCornerRadiusBase")) - bw)))
        painter.fillRect(toolbar_rect, to_qcolor(self.color("FillLight")))
        painter.restore()
        thickness = float(self.token("ElRichTextToolbarBorderThickness")[3])
        if thickness > 0:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(thickness)
            painter.setPen(pen)
            y = toolbar_rect.bottom() - thickness / 2.0
            painter.drawLine(QPointF(toolbar_rect.left(), y), QPointF(toolbar_rect.right(), y))

        button_font = self.make_font("ElFontSizeSmall", 500)
        for action_id, label, icon_name in _RICH_ACTIONS:
            button_rect = self._button_rects.get(action_id)
            if button_rect is None:
                continue
            active = bool(self._active.get(action_id))
            hovered = self._hover_button == action_id
            if active or hovered:
                paint_box(
                    painter,
                    button_rect,
                    bg=self.color("PrimaryLight9" if active else "FillDark"),
                    radius=float(self.token("ElRichTextToolbarButtonRadius")),
                )
            color = self.color("Primary" if active or hovered else "TextRegular")
            if icon_name:
                icon_size = button_rect.width() * 0.55
                icon_rect = QRectF(
                    button_rect.center().x() - icon_size / 2.0,
                    button_rect.center().y() - icon_size / 2.0,
                    icon_size,
                    icon_size,
                )
                ElIcons.paint(painter, icon_rect, icon_name, color)
            else:
                font = button_font
                if action_id == "bold":
                    font = self.make_font("ElFontSizeSmall", 700)
                elif action_id == "italic":
                    font = self.make_font("ElFontSizeSmall", 500, italic=True)
                elif action_id == "underline":
                    font = self.make_font("ElFontSizeSmall", 500, underline=True)
                elif action_id == "heading":
                    font = self.make_font("ElFontSizeSmall", 600)
                draw_text(
                    painter,
                    button_rect,
                    label,
                    font,
                    color,
                    align=Qt.AlignmentFlag.AlignCenter,
                )

    # -- 交互 -------------------------------------------------------------
    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._edit:
            if event.type() == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif event.type() == QEvent.Type.FocusOut:
                self._focused = False
                self.update()
        return super().eventFilter(obj, event)

    def _button_at(self, pos: QPointF) -> str | None:
        if not self._toolbar:
            return None
        if not self._button_rects:
            self._button_rects = self._build_button_rects()
        for action_id, rect in self._button_rects.items():
            if rect.contains(pos):
                return action_id
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        hit = self._button_at(event.position())
        if hit != self._hover_button:
            self._hover_button = hit
            self.setCursor(
                Qt.CursorShape.PointingHandCursor if hit else Qt.CursorShape.ArrowCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_button is not None:
            self._hover_button = None
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            hit = self._button_at(event.position())
            if hit:
                self._trigger_action(hit)
                event.accept()
                return
            self._edit.setFocus()
        super().mouseReleaseEvent(event)

    def _trigger_action(self, action_id: str) -> None:
        if action_id == "bold":
            self.toggle_bold()
        elif action_id == "italic":
            self.toggle_italic()
        elif action_id == "underline":
            self.toggle_underline()
        elif action_id == "heading":
            self.toggle_heading()
        elif action_id == "ul":
            self.toggle_list("ul")
        elif action_id == "ol":
            self.toggle_list("ol")
        elif action_id == "clear":
            self.clear_format()

    # -- 格式 API ---------------------------------------------------------
    def _base_point_size(self) -> float:
        return float(self.token("ElRichTextContentFontSize")) * 0.75

    def _on_format_changed(self, fmt: QTextCharFormat) -> None:
        self._active["bold"] = int(fmt.fontWeight()) >= 600
        self._active["italic"] = bool(fmt.fontItalic())
        self._active["underline"] = bool(fmt.fontUnderline())
        point = float(fmt.fontPointSize())
        self._active["heading"] = point > 0 and point > self._base_point_size() * 1.2
        self._sync_list_state()
        self.update()

    def _sync_active_from_cursor(self) -> None:
        cursor = self._edit.textCursor()
        fmt = cursor.charFormat()
        self._active["bold"] = int(fmt.fontWeight()) >= 600
        self._active["italic"] = bool(fmt.fontItalic())
        self._active["underline"] = bool(fmt.fontUnderline())
        point = float(fmt.fontPointSize())
        self._active["heading"] = point > 0 and point > self._base_point_size() * 1.2
        self._sync_list_state()
        self.update()

    def _sync_list_state(self) -> None:
        cursor = self._edit.textCursor()
        current_list = cursor.currentList()
        style = current_list.format().style() if current_list is not None else None
        self._active["ul"] = style in (
            QTextListFormat.Style.ListDisc,
            QTextListFormat.Style.ListCircle,
            QTextListFormat.Style.ListSquare,
        )
        self._active["ol"] = style in (
            QTextListFormat.Style.ListDecimal,
            QTextListFormat.Style.ListLowerAlpha,
            QTextListFormat.Style.ListUpperAlpha,
            QTextListFormat.Style.ListLowerRoman,
            QTextListFormat.Style.ListUpperRoman,
        )

    def set_bold(self, enabled: bool = True) -> None:
        """设置当前选区 / 插入点的加粗状态。"""
        fmt = self._edit.currentCharFormat()
        fmt.setFontWeight(QFont.Weight.Bold if enabled else QFont.Weight.Normal)
        self._edit.mergeCurrentCharFormat(fmt)
        self._edit.setFocus()
        self._sync_active_from_cursor()

    def set_italic(self, enabled: bool = True) -> None:
        """设置当前选区 / 插入点的斜体状态。"""
        fmt = self._edit.currentCharFormat()
        fmt.setFontItalic(bool(enabled))
        self._edit.mergeCurrentCharFormat(fmt)
        self._edit.setFocus()
        self._sync_active_from_cursor()

    def set_underline(self, enabled: bool = True) -> None:
        """设置当前选区 / 插入点的下划线状态。"""
        fmt = self._edit.currentCharFormat()
        fmt.setFontUnderline(bool(enabled))
        self._edit.mergeCurrentCharFormat(fmt)
        self._edit.setFocus()
        self._sync_active_from_cursor()

    def toggle_bold(self) -> None:
        self.set_bold(not self._active.get("bold", False))

    def toggle_italic(self) -> None:
        self.set_italic(not self._active.get("italic", False))

    def toggle_underline(self) -> None:
        self.set_underline(not self._active.get("underline", False))

    def set_alignment(self, alignment) -> None:
        """设置对齐方式：``"left"`` / ``"center"`` / ``"right"`` / ``"justify"`` 或 Qt 对齐标志。"""
        if isinstance(alignment, str):
            mapping = {
                "left": Qt.AlignmentFlag.AlignLeft,
                "center": Qt.AlignmentFlag.AlignHCenter,
                "right": Qt.AlignmentFlag.AlignRight,
                "justify": Qt.AlignmentFlag.AlignJustify,
            }
            flag = mapping.get(alignment.strip().lower())
            if flag is None:
                raise ValueError(f"未知对齐方式: {alignment}")
        else:
            flag = alignment
        self._edit.setAlignment(flag)
        self._edit.setFocus()

    def toggle_heading(self) -> None:
        """切换当前段落的标题样式（放大加粗 ↔ 正文）。"""
        active = bool(self._active.get("heading", False))
        base_px = float(self.token("ElRichTextContentFontSize"))
        fmt = QTextCharFormat()
        if active:
            fmt.setFontPointSize(self._base_point_size())
            fmt.setFontWeight(QFont.Weight.Normal)
        else:
            fmt.setFontPointSize(base_px * 1.6 * 0.75)
            fmt.setFontWeight(QFont.Weight.Bold)
        cursor = self._edit.textCursor()
        cursor.beginEditBlock()
        if not cursor.hasSelection():
            cursor.select(QTextCursor.SelectionType.BlockUnderCursor)
        cursor.mergeCharFormat(fmt)
        cursor.endEditBlock()
        self._edit.mergeCurrentCharFormat(fmt)
        self._edit.setFocus()
        self._sync_active_from_cursor()

    def toggle_list(self, kind: str = "ul") -> None:
        """切换当前段落的无序（``"ul"``）/ 有序（``"ol"``）列表。"""
        style = (
            QTextListFormat.Style.ListDecimal
            if str(kind).lower() == "ol"
            else QTextListFormat.Style.ListDisc
        )
        cursor = self._edit.textCursor()
        current_list = cursor.currentList()
        list_format = QTextListFormat()
        list_format.setStyle(style)
        list_format.setIndent(1)
        if current_list is not None and current_list.format().style() == style:
            # 再次点击同样的列表按钮：取消列表
            document = self._edit.document()
            start_block = document.findBlock(cursor.selectionStart())
            end_block = document.findBlock(cursor.selectionEnd())
            cursor.beginEditBlock()
            block = start_block
            while block.isValid():
                block_list = block.textList()
                if block_list is not None:
                    try:
                        block_list.remove(block)
                    except Exception:
                        block_cursor = QTextCursor(block)
                        block_format = block_cursor.blockFormat()
                        block_format.setObjectIndex(-1)
                        block_cursor.setBlockFormat(block_format)
                if block == end_block:
                    break
                block = block.next()
            cursor.endEditBlock()
        elif current_list is not None:
            current_list.setFormat(list_format)
        else:
            cursor.createList(list_format)
        self._edit.setFocus()
        self._sync_active_from_cursor()

    def clear_format(self) -> None:
        """清除当前选区 / 当前段落的字符格式并恢复正文样式。"""
        fmt = QTextCharFormat()
        fmt.setFontPointSize(self._base_point_size())
        fmt.setFontWeight(QFont.Weight.Normal)
        fmt.setFontItalic(False)
        fmt.setFontUnderline(False)
        cursor = self._edit.textCursor()
        cursor.beginEditBlock()
        if not cursor.hasSelection():
            cursor.select(QTextCursor.SelectionType.BlockUnderCursor)
        block = self._edit.document().findBlock(cursor.selectionStart())
        block_list = block.textList()
        if block_list is not None:
            try:
                block_list.remove(block)
            except Exception:
                block_format = QTextCursor(block).blockFormat()
                block_format.setObjectIndex(-1)
                QTextCursor(block).setBlockFormat(block_format)
        cursor.setCharFormat(fmt)
        cursor.endEditBlock()
        self._edit.mergeCurrentCharFormat(fmt)
        self._edit.setFocus()
        self._sync_active_from_cursor()
