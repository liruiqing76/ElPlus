"""AI 场景组件集合（15 个自绘控件）。

包含：ElChatStream / ElPromptComposer / ElReasoningTrace / ElToolCallCard /
ElDiffView / ElCitationList / ElArtifactCard / ElAgentPlan / ElContextMeter /
ElModelPicker / ElSuggestionChips / ElInlineAiToolbar / ElApprovalCard /
ElTerminalView / ElAgentTree。

全部继承 :class:`ElWidget`，配色 / 字号 / 间距来自主题令牌与语义色；
自绘为主，仅在输入域使用少量主题化 Qt 编辑控件。
"""

from __future__ import annotations

import copy
import json
import re
from datetime import datetime

from PySide6.QtCore import QEvent, QPointF, QRectF, QSize, Qt
from PySide6.QtGui import (
    QFontMetricsF,
    QPainter,
    QPalette,
    QPen,
)
from PySide6.QtWidgets import (
    QFrame,
    QPlainTextEdit,
    QSizePolicy,
)

from .._signal import ElSignal
from ..enums import ElOverlayPlacement
from ..icons import ElIcons
from ..overlay import ElOverlay
from ..painting import draw_text, paint_box, to_qcolor
from ..theme import ElTheme
from ..widget_base import ElWidget

__all__ = [
    "ElChatStream",
    "ElPromptComposer",
    "ElReasoningTrace",
    "ElToolCallCard",
    "ElDiffView",
    "ElCitationList",
    "ElArtifactCard",
    "ElAgentPlan",
    "ElContextMeter",
    "ElModelPicker",
    "ElSuggestionChips",
    "ElInlineAiToolbar",
    "ElApprovalCard",
    "ElTerminalView",
    "ElAgentTree",
]


# ── 通用工具 ─────────────────────────────────────────────────────────────────

_WRAP_TOKEN_RE = re.compile(r"[A-Za-z0-9_\-\.'\"@:/]+|\s+|.", re.UNICODE)


def _wrap_text(text: str, font, max_width: float) -> list[str]:
    """按像素宽度折行（兼容中英文、长单词与显式换行），返回行列表。"""
    metrics = QFontMetricsF(font)
    width_limit = max(1.0, float(max_width))
    result: list[str] = []
    for paragraph in str(text if text is not None else "").split("\n"):
        if paragraph == "":
            result.append("")
            continue
        tokens = _WRAP_TOKEN_RE.findall(paragraph)
        line = ""
        for token in tokens:
            if token.isspace():
                if not line:
                    continue
                candidate = line + " "
                if metrics.horizontalAdvance(candidate) <= width_limit:
                    line = candidate
                else:
                    result.append(line.rstrip())
                    line = ""
                continue
            candidate = line + token
            if line and metrics.horizontalAdvance(candidate) > width_limit:
                result.append(line.rstrip())
                line = ""
            if not line and metrics.horizontalAdvance(token) > width_limit:
                chunk = ""
                for char in token:
                    if chunk and metrics.horizontalAdvance(chunk + char) > width_limit:
                        result.append(chunk)
                        chunk = ""
                    chunk += char
                line = chunk
            else:
                line = candidate if line else token
        result.append(line.rstrip())
    return result or [""]


def _wrapped_height(text: str, font, max_width: float) -> float:
    """折行后文本高度（像素）。"""
    lines = _wrap_text(text, font, max_width)
    return len(lines) * QFontMetricsF(font).lineSpacing()


def _elide_text(text: str, font, width: float) -> str:
    """按宽度省略截断。"""
    if width <= 0:
        return ""
    return QFontMetricsF(font).elidedText(str(text or ""), Qt.TextElideMode.ElideRight, width)


def _format_number(value) -> str:
    """千分位数字格式（整数无小数，浮点最多两位）。"""
    if value is None:
        return ""
    try:
        number = float(value)
    except (TypeError, ValueError):
        return str(value)
    if abs(number - round(number)) < 1e-9:
        return f"{int(round(number)):,}"
    return f"{number:,.2f}".rstrip("0").rstrip(".")


def _format_size(size_bytes) -> str:
    """字节数格式化为 B / KB / MB / GB / TB。"""
    if size_bytes is None:
        return ""
    try:
        value = float(size_bytes)
    except (TypeError, ValueError):
        return str(size_bytes)
    if value < 0:
        value = 0.0
    units = ("B", "KB", "MB", "GB", "TB")
    index = 0
    while value >= 1024.0 and index < len(units) - 1:
        value /= 1024.0
        index += 1
    if index == 0:
        return f"{int(round(value))} B"
    text = f"{value:.2f}".rstrip("0").rstrip(".")
    return f"{text} {units[index]}"


def _format_duration(duration_ms) -> str:
    """耗时毫秒格式化为 ``120 ms`` 或 ``1.25 s``。"""
    if duration_ms is None:
        return ""
    try:
        value = float(duration_ms)
    except (TypeError, ValueError):
        return str(duration_ms)
    if value < 1000.0:
        return f"{int(round(value))} ms"
    seconds = value / 1000.0
    text = f"{seconds:.2f}".rstrip("0").rstrip(".")
    return f"{text} s"


def _is_zh(widget: ElWidget) -> bool:
    return str(widget.locale().name).lower().startswith("zh")


def _preferred_width(widget: ElWidget, factor: float = 15.0) -> float:
    return float(widget.token("ElControlHeightDefault")) * factor


def _normalize_tool_status(value) -> str:
    key = str(value or "Pending").strip().lower().replace("_", "").replace("-", "")
    mapping = {
        "pending": "Pending",
        "queued": "Pending",
        "waiting": "Pending",
        "running": "Running",
        "active": "Running",
        "inprogress": "Running",
        "success": "Success",
        "succeeded": "Success",
        "done": "Success",
        "completed": "Success",
        "error": "Error",
        "failed": "Error",
        "failure": "Error",
    }
    return mapping.get(key, "Pending")


def _normalize_plan_status(value) -> str:
    key = str(value or "Pending").strip().lower().replace("_", "").replace("-", "")
    mapping = {
        "pending": "Pending",
        "queued": "Pending",
        "waiting": "Pending",
        "running": "Running",
        "active": "Running",
        "inprogress": "Running",
        "done": "Done",
        "completed": "Done",
        "complete": "Done",
        "success": "Done",
        "succeeded": "Done",
        "error": "Error",
        "failed": "Error",
        "failure": "Error",
        "skipped": "Skipped",
        "skip": "Skipped",
        "cancelled": "Skipped",
        "canceled": "Skipped",
    }
    return mapping.get(key, "Pending")


def _normalize_agent_status(value) -> str:
    key = str(value or "Pending").strip().lower().replace("_", "").replace("-", "")
    mapping = {
        "pending": "Pending",
        "queued": "Pending",
        "waiting": "Pending",
        "running": "Running",
        "active": "Running",
        "inprogress": "Running",
        "done": "Done",
        "completed": "Done",
        "complete": "Done",
        "success": "Done",
        "error": "Error",
        "failed": "Error",
        "failure": "Error",
    }
    return mapping.get(key, "Pending")


def _normalize_approval_status(value) -> str:
    key = str(value or "Pending").strip().lower().replace("_", "").replace("-", "")
    mapping = {
        "pending": "Pending",
        "waiting": "Pending",
        "approve": "Approved",
        "approved": "Approved",
        "reject": "Rejected",
        "rejected": "Rejected",
    }
    return mapping.get(key, "Pending")


def _draw_wrapped_lines(
    painter: QPainter,
    lines: list[str],
    font,
    color,
    left: float,
    top: float,
    width: float,
    line_height: float,
    *,
    align=Qt.AlignmentFlag.AlignLeft,
    max_lines: int | None = None,
    elide_last: bool = True,
) -> float:
    """逐行绘制已折行文本，返回绘制高度。"""
    metrics = QFontMetricsF(font)
    display = list(lines)
    if max_lines is not None and len(display) > max_lines:
        display = display[:max_lines]
        if display and elide_last:
            display[-1] = metrics.elidedText(display[-1] + "…", Qt.TextElideMode.ElideRight, max(0.0, width))
    for index, line in enumerate(display):
        draw_text(
            painter,
            QRectF(left, top + index * line_height, max(0.0, width), line_height),
            line,
            font,
            color,
            align=align | Qt.AlignmentFlag.AlignVCenter,
        )
    return len(display) * line_height


# ── 1. 聊天消息流 ────────────────────────────────────────────────────────────


class ElChatStream(ElWidget):
    """聊天消息流：自绘气泡、角色 / 头像 / 时间、流式追加与滚轮滚动。"""

    def __init__(self, messages=None, parent=None) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self.message_added = ElSignal()
        self._messages: list[dict] = []
        self._scroll = 0.0
        self._content_height = 0.0
        self._view_height = 0.0
        self._layout_cache: dict | None = None
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self.setMinimumSize(
            int(round(float(self.token("ElControlHeightSmall")) * 10.0)),
            int(round(float(self.token("ElControlHeightSmall")) * 5.0)),
        )
        if messages:
            for item in messages:
                if isinstance(item, dict):
                    self._messages.append(self._make_message(
                        item.get("role", "assistant"),
                        item.get("content", ""),
                        name=item.get("name"),
                        avatar=item.get("avatar"),
                        streaming=bool(item.get("streaming", False)),
                        timestamp=item.get("timestamp"),
                    ))
            self._scroll_to_bottom()

    # -- 数据 -------------------------------------------------------------
    def _normalize_role(self, role) -> str:
        text = str(role or "assistant").strip().lower()
        return text if text in ("user", "assistant", "system", "tool") else "assistant"

    def _default_name(self, role: str) -> str:
        zh = _is_zh(self)
        mapping = {
            "user": "用户" if zh else "User",
            "assistant": "助手" if zh else "Assistant",
            "system": "系统" if zh else "System",
            "tool": "工具" if zh else "Tool",
        }
        return mapping.get(role, role)

    def _make_message(
        self,
        role,
        content,
        *,
        name=None,
        avatar=None,
        streaming: bool = False,
        timestamp=None,
    ) -> dict:
        role_name = self._normalize_role(role)
        display_name = str(name) if name is not None and str(name) else self._default_name(role_name)
        stamp = str(timestamp) if timestamp is not None else datetime.now().strftime("%H:%M")
        return {
            "role": role_name,
            "content": str(content if content is not None else ""),
            "name": display_name,
            "avatar": avatar,
            "streaming": bool(streaming),
            "timestamp": stamp,
        }

    def add_message(
        self,
        role: str,
        content: str,
        *,
        name: str | None = None,
        avatar=None,
        streaming: bool = False,
        timestamp=None,
    ) -> dict:
        """追加一条消息并触发 ``message_added`` / ``changed``。"""
        message = self._make_message(
            role,
            content,
            name=name,
            avatar=avatar,
            streaming=streaming,
            timestamp=timestamp,
        )
        self._messages.append(message)
        self._scroll_to_bottom()
        self.message_added.emit(dict(message))
        self.changed.emit()
        self._refresh()
        return message

    def append_chunk(self, text: str) -> dict | None:
        """向最后一条助手消息追加流式文本并触发 ``changed``。"""
        target = None
        for message in reversed(self._messages):
            if message["role"] == "assistant":
                target = message
                break
        chunk = str(text if text is not None else "")
        if target is None:
            return self.add_message("assistant", chunk, streaming=True)
        target["content"] = str(target["content"]) + chunk
        target["streaming"] = True
        self._scroll_to_bottom()
        self.changed.emit()
        self._refresh()
        return target

    def finish_streaming(self) -> None:
        """结束最后一条助手消息的流式状态。"""
        for message in reversed(self._messages):
            if message["role"] == "assistant":
                if message.get("streaming"):
                    message["streaming"] = False
                    self.changed.emit()
                    self._refresh()
                break

    def clear(self) -> None:
        """清空所有消息。"""
        if not self._messages:
            return
        self._messages = []
        self._scroll = 0.0
        self._layout_cache = None
        self.changed.emit()
        self._refresh()

    @property
    def messages(self) -> list[dict]:
        """消息列表（返回浅拷贝，避免外部直接修改内部状态）。"""
        return [dict(message) for message in self._messages]

    # -- 布局 -------------------------------------------------------------
    def _padding(self) -> tuple[float, float, float, float]:
        pad = self.token("ElChatStreamPadding")
        return (float(pad[0]), float(pad[1]), float(pad[2]), float(pad[3]))

    def _build_layout(self, width: float) -> dict:
        pad = self._padding()
        content_w = max(1.0, float(width) - pad[0] - pad[2])
        author_font = self.make_font("ElChatStreamAuthorFontSize", 400)
        author_metrics = QFontMetricsF(author_font)
        text_font = self.make_font("ElChatStreamTextFontSize", 400)
        text_metrics = QFontMetricsF(text_font)
        author_margin = float(self.token("ElChatStreamAuthorMargin")[3])
        message_margin = float(self.token("ElChatStreamMessageMargin")[3])
        bubble_pad = self.token("ElChatStreamBubblePadding")
        bubble_max = float(self.token("ElChatStreamBubbleMaxWidth"))
        avatar_size = float(self.token("ElControlHeightSmall"))
        gap = float(self.token("ElSpacingSm"))
        items: list[dict] = []
        y = 0.0
        for message in self._messages:
            role = message["role"]
            if role == "system":
                lines = _wrap_text(message["content"], author_font, content_w)
                line_h = author_metrics.lineSpacing()
                height = len(lines) * line_h
                items.append({
                    "kind": "system",
                    "message": message,
                    "y": y,
                    "height": height,
                    "lines": lines,
                    "line_h": line_h,
                })
                y += height + message_margin
                continue
            display_text = message["content"]
            if message.get("streaming"):
                display_text += "\u258c"
            max_bubble_w = min(bubble_max, max(40.0, content_w - avatar_size - gap))
            text_limit = max(1.0, max_bubble_w - float(bubble_pad[0]) - float(bubble_pad[2]))
            lines = _wrap_text(display_text, text_font, text_limit)
            text_w = max((text_metrics.horizontalAdvance(line) for line in lines), default=0.0)
            bubble_w = min(max_bubble_w, max(float(bubble_pad[0]) + float(bubble_pad[2]), text_w + float(bubble_pad[0]) + float(bubble_pad[2])))
            text_h = len(lines) * text_metrics.lineSpacing()
            bubble_h = float(bubble_pad[1]) + float(bubble_pad[3]) + text_h
            author_text = " · ".join(part for part in (message.get("name", ""), message.get("timestamp", "")) if part)
            author_w = author_metrics.horizontalAdvance(author_text)
            author_h = author_metrics.height()
            top_bubble = author_h + author_margin
            item_h = max(avatar_size, top_bubble + bubble_h)
            if role == "user":
                avatar_rect = QRectF(content_w - avatar_size, 0.0, avatar_size, avatar_size)
                bubble_left = content_w - avatar_size - gap - bubble_w
                bubble_rect = QRectF(bubble_left, top_bubble, bubble_w, bubble_h)
                author_right = bubble_rect.right()
            else:
                avatar_rect = QRectF(0.0, 0.0, avatar_size, avatar_size)
                bubble_left = avatar_size + gap
                bubble_rect = QRectF(bubble_left, top_bubble, bubble_w, bubble_h)
                author_right = bubble_rect.left() + max(bubble_w, author_w)
            author_left = author_right - max(bubble_w, author_w) if role == "user" else bubble_rect.left()
            author_rect = QRectF(author_left, 0.0, max(bubble_w, author_w), author_h)
            items.append({
                "kind": "bubble",
                "role": role,
                "message": message,
                "y": y,
                "height": item_h,
                "avatar_rect": avatar_rect,
                "bubble_rect": bubble_rect,
                "author_rect": author_rect,
                "author_text": author_text,
                "lines": lines,
                "text_h": text_h,
                "bubble_pad": bubble_pad,
                "line_h": text_metrics.lineSpacing(),
                "bubble_w": bubble_w,
                "bubble_h": bubble_h,
            })
            y += item_h + message_margin
        total_h = y
        return {
            "items": items,
            "total_height": total_h,
            "content_width": content_w,
            "author_font": author_font,
            "text_font": text_font,
            "author_metrics": author_metrics,
            "text_line_h": text_metrics.lineSpacing(),
            "author_h": author_metrics.height(),
        }

    def _current_width(self) -> float:
        return float(self.width()) if self.width() > 1 else self._preferred_width()

    def _preferred_width(self) -> float:
        return _preferred_width(self, 15.0)

    def _recompute_metrics(self) -> dict:
        layout = self._build_layout(self._current_width())
        self._layout_cache = layout
        self._content_height = float(layout["total_height"])
        pad = self._padding()
        view_h = float(self.height()) - pad[1] - pad[3] if self.height() > 1 else float(self.sizeHint().height()) - pad[1] - pad[3]
        self._view_height = max(1.0, view_h)
        self._clamp_scroll()
        return layout

    def _clamp_scroll(self) -> None:
        max_scroll = max(0.0, self._content_height - self._view_height)
        self._scroll = max(0.0, min(max_scroll, self._scroll))

    def _scroll_to_bottom(self) -> None:
        self._recompute_metrics()
        self._scroll = max(0.0, self._content_height - self._view_height)

    def sizeHint(self) -> QSize:  # noqa: N802
        width = self._preferred_width()
        height = float(self.token("ElControlHeightDefault")) * 10.0
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        border_w = float(self.token("ElChatStreamBorderWidth")[0])
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=border_w,
            radius=float(self.token("ElChatStreamRadius")),
        )
        pad = self._padding()
        inner = rect.adjusted(pad[0], pad[1], -pad[2], -pad[3])
        if inner.width() <= 1 or inner.height() <= 1:
            return
        layout = self._build_layout(inner.width())
        self._layout_cache = layout
        self._content_height = float(layout["total_height"])
        self._view_height = max(1.0, inner.height())
        self._clamp_scroll()
        if not self._messages:
            draw_text(
                painter,
                inner,
                self.locale().text("el.common.noContent", "暂无内容"),
                self.make_font("ElChatStreamTextFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        painter.save()
        painter.setClipRect(inner)
        painter.translate(inner.left(), inner.top() - self._scroll)
        author_font = layout["author_font"]
        text_font = layout["text_font"]
        line_h = layout["text_line_h"]
        bubble_radius = float(self.token("ElChatStreamBubbleRadius"))
        bubble_border = float(self.token("ElChatStreamBubbleBorderWidth")[0])
        avatar_small = self.make_font("ElChatStreamAuthorFontSize", 600)
        for item in layout["items"]:
            if item["kind"] == "system":
                top = item["y"]
                # 用折行后的行逐行居中绘制，避免标点/长文本溢出
                for index, line in enumerate(item["lines"]):
                    draw_text(
                        painter,
                        QRectF(0.0, top + index * item["line_h"], layout["content_width"], item["line_h"]),
                        line,
                        author_font,
                        self.color("TextSecondary"),
                        align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
                    )
                continue
            top = item["y"]
            role = item["role"]
            message = item["message"]
            # 头像
            avatar_rect = QRectF(item["avatar_rect"]).translated(0.0, top)
            if role == "user":
                avatar_bg, avatar_fg = self.color("Primary"), self.color("White")
            elif role == "tool":
                avatar_bg, avatar_fg = self.color("InfoLight9"), self.color("Info")
            else:
                avatar_bg, avatar_fg = self.color("PrimaryLight9"), self.color("Primary")
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(avatar_bg))
            painter.drawEllipse(avatar_rect)
            avatar_value = message.get("avatar")
            if isinstance(avatar_value, str) and avatar_value and ElIcons.has(avatar_value):
                icon_size = avatar_rect.width() * 0.55
                ElIcons.paint(
                    painter,
                    QRectF(
                        avatar_rect.center().x() - icon_size / 2.0,
                        avatar_rect.center().y() - icon_size / 2.0,
                        icon_size,
                        icon_size,
                    ),
                    avatar_value,
                    avatar_fg,
                )
            else:
                label = str(avatar_value) if isinstance(avatar_value, str) and avatar_value else (message.get("name") or role)[:1]
                draw_text(painter, avatar_rect, label, avatar_small, avatar_fg, align=Qt.AlignmentFlag.AlignCenter)
            # 气泡
            bubble_rect = QRectF(item["bubble_rect"]).translated(0.0, top)
            if role == "user":
                bubble_bg, bubble_border_color, text_color = self.color("Primary"), self.color("Primary"), self.color("White")
            elif role == "tool":
                bubble_bg, bubble_border_color, text_color = self.color("FillLight"), self.color("BorderLight"), self.color("TextRegular")
            else:
                bubble_bg, bubble_border_color, text_color = self.color("FillLight"), self.color("BorderLight"), self.color("TextPrimary")
            paint_box(
                painter,
                bubble_rect,
                bg=bubble_bg,
                border=bubble_border_color,
                border_width=bubble_border,
                radius=bubble_radius,
            )
            _draw_wrapped_lines(
                painter,
                item["lines"],
                text_font,
                text_color,
                bubble_rect.left() + float(item["bubble_pad"][0]),
                bubble_rect.top() + float(item["bubble_pad"][1]),
                max(0.0, bubble_rect.width() - float(item["bubble_pad"][0]) - float(item["bubble_pad"][2])),
                line_h,
            )
            # 角色名 + 时间
            author_rect = QRectF(item["author_rect"]).translated(0.0, top)
            draw_text(
                painter,
                author_rect,
                item["author_text"],
                author_font,
                self.color("TextSecondary"),
                align=(Qt.AlignmentFlag.AlignRight if role == "user" else Qt.AlignmentFlag.AlignLeft)
                | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        painter.restore()
        # 滚动条指示
        if self._content_height > self._view_height + 0.5:
            bar_w = max(2.0, float(self.token("ElSpacingXs")))
            thumb_h = max(float(self.token("ElSpacingLg")), self._view_height * self._view_height / self._content_height)
            max_scroll = max(1.0, self._content_height - self._view_height)
            ratio = self._scroll / max_scroll
            bar_x = inner.right() - bar_w
            bar_y = inner.top() + (self._view_height - thumb_h) * ratio
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("TextDisabled")))
            painter.drawRoundedRect(QRectF(bar_x, bar_y, bar_w, thumb_h), bar_w / 2.0, bar_w / 2.0)

    # -- 交互 -------------------------------------------------------------
    def wheelEvent(self, event) -> None:  # noqa: N802
        if self._content_height > self._view_height + 0.5:
            step = float(self.token("ElChatStreamTextFontSize")) * 1.6 * 3.0
            delta = -event.angleDelta().y() / 120.0 * step
            self._scroll += delta
            self._clamp_scroll()
            self.update()
            event.accept()
            return
        super().wheelEvent(event)


# ── 2. AI 提示词输入区 ───────────────────────────────────────────────────────


class ElPromptComposer(ElWidget):
    """AI 提示词输入区：多行输入 + 底部工具行（模型 / 附件 / 字数 / 发送）。"""

    def __init__(
        self,
        text: str = "",
        *,
        placeholder: str = "",
        disabled: bool = False,
        loading: bool = False,
        model: str = "",
        models=None,
        clear_on_submit: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.submit = ElSignal()
        self.changed = ElSignal()
        self.model_changed = ElSignal()
        self.attach_clicked = ElSignal()
        self._placeholder = str(placeholder or "")
        self._loading = bool(loading)
        self._model = str(model or "")
        self._models: list[str] = []
        if models:
            for entry in models:
                if isinstance(entry, dict):
                    label = str(entry.get("name", entry.get("id", "")))
                else:
                    label = str(entry)
                if label:
                    self._models.append(label)
            if not self._model and self._models:
                self._model = self._models[0]
        self._clear_on_submit = bool(clear_on_submit)
        self._focused = False
        self._hover_send = False
        self._hover_attach = False
        self._hover_model = False
        self._send_rect = QRectF()
        self._attach_rect = QRectF()
        self._model_rect = QRectF()
        self._syncing = False
        self._editor = QPlainTextEdit(self)
        self._editor.setFrameShape(QFrame.Shape.NoFrame)
        self._editor.setVerticalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAsNeeded)
        self._editor.setHorizontalScrollBarPolicy(Qt.ScrollBarPolicy.ScrollBarAlwaysOff)
        self._editor.setPlaceholderText(self._placeholder)
        self._editor.setMouseTracking(True)
        self._editor.installEventFilter(self)
        self._editor.textChanged.connect(self._on_text_changed)
        if text:
            self._syncing = True
            try:
                self._editor.setPlainText(str(text))
            finally:
                self._syncing = False
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setMinimumHeight(int(round(self._min_widget_height())))
        self.setEnabled(not disabled)
        self._apply_editor_style()
        self._layout_children()

    # -- 属性与数据 -------------------------------------------------------
    @property
    def text(self) -> str:
        return self._editor.toPlainText()

    @text.setter
    def text(self, value: str) -> None:
        value = str(value if value is not None else "")
        if value == self.text:
            return
        self._syncing = True
        try:
            self._editor.setPlainText(value)
        finally:
            self._syncing = False
        self._refresh()

    value = text

    @property
    def placeholder(self) -> str:
        return self._placeholder

    @placeholder.setter
    def placeholder(self, value: str) -> None:
        self._placeholder = str(value or "")
        self._editor.setPlaceholderText(self._placeholder)
        self.update()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, flag: bool) -> None:
        self.setEnabled(not bool(flag))
        self._editor.setEnabled(not bool(flag))
        self._apply_editor_style()
        self.update()

    @property
    def loading(self) -> bool:
        return self._loading

    @loading.setter
    def loading(self, flag: bool) -> None:
        self._loading = bool(flag)
        self.update()

    @property
    def model(self) -> str:
        return self._model

    @model.setter
    def model(self, value: str) -> None:
        self._model = str(value or "")
        self.update()

    @property
    def models(self) -> list[str]:
        return list(self._models)

    def set_models(self, models) -> None:
        """设置可选模型列表（点击模型标签循环切换）。"""
        result: list[str] = []
        for entry in models or []:
            label = str(entry.get("name", entry.get("id", ""))) if isinstance(entry, dict) else str(entry)
            if label:
                result.append(label)
        self._models = result
        if self._model not in result and result:
            self._model = result[0]
        self.update()

    def clear(self) -> None:
        """清空输入内容。"""
        self._editor.clear()

    def _on_text_changed(self) -> None:
        if self._syncing:
            return
        self.changed.emit(self.text)
        self.update()

    # -- 样式与布局 -------------------------------------------------------
    def _padding(self) -> tuple[float, float, float, float]:
        pad = self.token("ElPromptComposerPadding")
        return (float(pad[0]), float(pad[1]), float(pad[2]), float(pad[3]))

    def _action_height(self) -> float:
        return float(self.token("ElPromptComposerActionHeight"))

    def _toolbar_height(self) -> float:
        return self._action_height()

    def _footer_gap(self) -> float:
        return float(self.token("ElPromptComposerFooterGap")[1])

    def _min_widget_height(self) -> float:
        """由输入区最小高度 + 工具栏 / 边距令牌推导的最小总高度。"""
        pad = self._padding()
        input_pad = self.token("ElPromptComposerInputPadding")
        required = (
            self._toolbar_height()
            + self._footer_gap()
            + float(self.token("ElPromptComposerInputMinHeight"))
            + float(pad[1])
            + float(pad[3])
            + float(input_pad[1])
            + float(input_pad[3])
            + float(self.token("ElPromptComposerBorderWidth")[0]) * 2.0
        )
        return max(float(self.token("ElPromptComposerMinHeight")), required)

    def _apply_editor_style(self) -> None:
        font = self.make_font("ElPromptComposerInputFontSize", 400)
        self._editor.setFont(font)
        self._editor.document().setDocumentMargin(0.0)
        text_color = self.color("TextDisabled" if not self.isEnabled() else "TextRegular")
        self._editor.setStyleSheet(
            "QPlainTextEdit {"
            " background: transparent;"
            " border: none;"
            f" color: {text_color.to_hex()};"
            f" selection-background-color: {self.color('PrimaryLight5').to_hex()};"
            f" selection-color: {self.color('TextPrimary').to_hex()};"
            "}"
        )
        palette = self._editor.palette()
        palette.setColor(QPalette.ColorRole.Base, Qt.GlobalColor.transparent)
        palette.setColor(QPalette.ColorRole.Text, to_qcolor(text_color))
        palette.setColor(QPalette.ColorRole.PlaceholderText, to_qcolor(self.color("TextPlaceholder")))
        self._editor.setPalette(palette)
        self._editor.viewport().setAutoFillBackground(False)

    def _inner_rect(self) -> QRectF:
        rect = QRectF(self.rect())
        bw = float(self.token("ElPromptComposerBorderWidth")[0])
        pad = self._padding()
        return rect.adjusted(bw + pad[0], bw + pad[1], -(bw + pad[2]), -(bw + pad[3]))

    def _layout_children(self) -> None:
        inner = self._inner_rect()
        input_pad = self.token("ElPromptComposerInputPadding")
        toolbar_h = self._toolbar_height()
        footer_gap = self._footer_gap()
        left = inner.left() + float(input_pad[0])
        top = inner.top() + float(input_pad[1])
        width = max(1.0, inner.width() - float(input_pad[0]) - float(input_pad[2]))
        bottom = inner.bottom() - toolbar_h - footer_gap - float(input_pad[3])
        height = max(1.0, bottom - top)
        self._editor.setGeometry(int(round(left)), int(round(top)), int(round(width)), int(round(height)))

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._layout_children()

    def _on_theme_changed(self) -> None:
        self._apply_editor_style()
        super()._on_theme_changed()

    # -- 工具栏命中区域 ---------------------------------------------------
    def _model_display(self) -> str:
        if self._model:
            return self._model
        if self._models:
            return self._models[0]
        return self.locale().text("ai.prompt.defaultModel", "默认模型")

    def _send_text(self) -> str:
        if self._loading:
            return self.locale().text("ai.prompt.sending", "发送中…")
        return self.locale().text("ai.prompt.send", "发送")

    def _build_toolbar(self) -> dict:
        inner = self._inner_rect()
        if inner.width() <= 1:
            return {}
        toolbar_h = self._toolbar_height()
        bar = QRectF(inner.left(), inner.bottom() - toolbar_h, inner.width(), toolbar_h)
        footer_font_size = float(self.token("ElPromptComposerFooterFontSize"))
        footer_font = self.make_font("ElPromptComposerFooterFontSize", 400)
        footer_metrics = QFontMetricsF(footer_font)
        action_font = self.make_font("ElPromptComposerActionFontSize", 500)
        action_metrics = QFontMetricsF(action_font)
        action_pad = self.token("ElPromptComposerActionPadding")
        send_text = self._send_text()
        send_w = float(action_pad[0]) + float(action_pad[2]) + action_metrics.horizontalAdvance(send_text)
        send_rect = QRectF(bar.right() - send_w, bar.top(), send_w, action_h := self._action_height())
        # 字数统计
        count = len(self.text)
        count_text = f"{count} 字" if _is_zh(self) else f"{count} chars"
        count_w = footer_metrics.horizontalAdvance(count_text)
        count_rect = QRectF(
            send_rect.left() - float(self.token("ElSpacingMd")) - count_w,
            bar.top(),
            count_w,
            action_h,
        )
        # 左侧：模型标签 + 附件按钮 + 提示
        x = bar.left()
        model_text = self._model_display()
        model_font = self.make_font("ElPromptComposerFooterFontSize", 500)
        model_metrics = QFontMetricsF(model_font)
        icon_size = footer_font_size
        model_gap = float(self.token("ElSpacingXs"))
        model_pad = float(self.token("ElSpacingSm"))
        model_w = model_pad * 2.0 + icon_size + model_gap + model_metrics.horizontalAdvance(model_text) + model_gap + icon_size
        model_rect = QRectF(x, bar.top(), model_w, action_h)
        x += model_w + float(self.token("ElSpacingSm"))
        attach_size = action_h
        attach_rect = QRectF(x, bar.top(), attach_size, attach_size)
        x += attach_size + float(self.token("ElSpacingMd"))
        hint_text = self.locale().text("ai.prompt.hint", "Ctrl + Enter 发送")
        hint_w = footer_metrics.horizontalAdvance(hint_text)
        hint_rect = QRectF(x, bar.top(), hint_w, action_h)
        return {
            "bar": bar,
            "send_rect": send_rect,
            "send_text": send_text,
            "action_font": action_font,
            "count_text": count_text,
            "count_rect": count_rect,
            "footer_font": footer_font,
            "model_rect": model_rect,
            "model_text": model_text,
            "model_font": model_font,
            "icon_size": icon_size,
            "model_gap": model_gap,
            "model_pad": model_pad,
            "attach_rect": attach_rect,
            "hint_text": hint_text,
            "hint_rect": hint_rect,
            "action_h": action_h,
        }

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        bw = float(self.token("ElPromptComposerBorderWidth")[0])
        if not self.isEnabled():
            bg, border = self.color("DisabledBg"), self.color("DisabledBorder")
        else:
            bg = self.color("BgBase")
            if self._focused:
                border = self.color("Primary")
            elif self._hover:
                border = self.color("TextDisabled")
            else:
                border = self.color("Border")
        paint_box(
            painter,
            rect,
            bg=bg,
            border=border,
            border_width=bw,
            radius=float(self.token("ElPromptComposerRadius")),
        )
        info = self._build_toolbar()
        if not info:
            return
        self._send_rect = info["send_rect"]
        self._attach_rect = info["attach_rect"]
        self._model_rect = info["model_rect"]
        action_h = info["action_h"]

        # 模型标签
        model_rect = info["model_rect"]
        if self._model:
            hover = self._hover_model
            paint_box(
                painter,
                model_rect,
                bg=self.color("FillDark" if hover else "FillLight"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElCornerRadiusBase")),
            )
        else:
            hover = False
        model_color = self.color("Primary" if hover and self._model else "TextRegular")
        icon_size = info["icon_size"]
        icon_x = model_rect.left() + info["model_pad"]
        ElIcons.paint(
            painter,
            QRectF(icon_x, model_rect.center().y() - icon_size / 2.0, icon_size, icon_size),
            "cpu",
            model_color,
        )
        text_left = icon_x + icon_size + info["model_gap"]
        text_right = model_rect.right() - info["model_pad"] - icon_size - info["model_gap"]
        draw_text(
            painter,
            QRectF(text_left, model_rect.top(), max(0.0, text_right - text_left), action_h),
            info["model_text"],
            info["model_font"],
            model_color,
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        ElIcons.paint(
            painter,
            QRectF(model_rect.right() - info["model_pad"] - icon_size, model_rect.center().y() - icon_size / 2.0, icon_size, icon_size),
            "arrow-down",
            self.color("TextSecondary"),
        )
        # 附件按钮
        attach_rect = info["attach_rect"]
        if self._hover_attach and self.isEnabled():
            paint_box(
                painter,
                attach_rect,
                bg=self.color("FillLight"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElCornerRadiusBase")),
            )
        attach_icon = attach_rect.width() * 0.5
        ElIcons.paint(
            painter,
            QRectF(
                attach_rect.center().x() - attach_icon / 2.0,
                attach_rect.center().y() - attach_icon / 2.0,
                attach_icon,
                attach_icon,
            ),
            "paperclip",
            self.color("Primary" if self._hover_attach and self.isEnabled() else "TextSecondary"),
        )
        # 提示文字
        draw_text(
            painter,
            info["hint_rect"],
            info["hint_text"],
            info["footer_font"],
            self.color("TextPlaceholder"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        # 字数统计
        draw_text(
            painter,
            info["count_rect"],
            info["count_text"],
            info["footer_font"],
            self.color("TextSecondary"),
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        # 发送按钮
        send_rect = info["send_rect"]
        has_text = bool(self.text.strip())
        enabled = self.isEnabled() and not self._loading and has_text
        if not self.isEnabled():
            send_bg, send_fg = self.color("DisabledBg"), self.color("DisabledText")
        elif self._loading:
            send_bg, send_fg = self.color("PrimaryLight5"), self.color("White")
        elif not has_text:
            send_bg, send_fg = self.color("PrimaryLight8"), self.color("White")
        elif self._hover_send:
            send_bg, send_fg = self.color("PrimaryLight3"), self.color("White")
        else:
            send_bg, send_fg = self.color("Primary"), self.color("White")
        paint_box(
            painter,
            send_rect,
            bg=send_bg,
            border=send_bg,
            border_width=float(self.token("ElPromptComposerActionBorderWidth")[0]),
            radius=float(self.token("ElPromptComposerActionRadius")),
        )
        draw_text(
            painter,
            send_rect,
            info["send_text"],
            info["action_font"],
            send_fg,
            align=Qt.AlignmentFlag.AlignCenter,
        )

    # -- 交互 -------------------------------------------------------------
    def eventFilter(self, obj, event) -> bool:  # noqa: N802
        if obj is self._editor:
            if event.type() == QEvent.Type.FocusIn:
                self._focused = True
                self.update()
            elif event.type() == QEvent.Type.FocusOut:
                self._focused = False
                self.update()
            elif event.type() == QEvent.Type.KeyPress:
                if (
                    event.key() in (Qt.Key.Key_Return, Qt.Key.Key_Enter)
                    and event.modifiers() & Qt.KeyboardModifier.ControlModifier
                ):
                    self.submit_text()
                    event.accept()
                    return True
        return super().eventFilter(obj, event)

    def submit_text(self) -> None:
        """提交当前文本（``submit(text)``），并按 ``clear_on_submit`` 决定是否清空。"""
        if not self.isEnabled() or self._loading:
            return
        content = self.text
        if not content.strip():
            return
        self.submit.emit(content)
        if self._clear_on_submit:
            self.clear()

    def _update_hover(self, pos: QPointF) -> None:
        over_send = self._send_rect.contains(pos)
        over_attach = self._attach_rect.contains(pos)
        over_model = self._model_rect.contains(pos) and bool(self._model)
        if (over_send, over_attach, over_model) != (self._hover_send, self._hover_attach, self._hover_model):
            self._hover_send = over_send
            self._hover_attach = over_attach
            self._hover_model = over_model
            self.setCursor(
                Qt.CursorShape.PointingHandCursor if (over_send or over_attach or over_model) else Qt.CursorShape.ArrowCursor
            )
            self.update()

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        self._update_hover(event.position())
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_send or self._hover_attach or self._hover_model:
            self._hover_send = self._hover_attach = self._hover_model = False
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            pos = event.position()
            if self._send_rect.isNull():
                info = self._build_toolbar()
                if info:
                    self._send_rect = info["send_rect"]
                    self._attach_rect = info["attach_rect"]
                    self._model_rect = info["model_rect"]
            if self._send_rect.contains(pos):
                self.submit_text()
                event.accept()
                return
            if self._attach_rect.contains(pos):
                self.attach_clicked.emit()
                event.accept()
                return
            if self._model_rect.contains(pos) and self._model:
                if len(self._models) > 1:
                    index = self._models.index(self._model) if self._model in self._models else -1
                    self._model = self._models[(index + 1) % len(self._models)]
                    self.model_changed.emit(self._model)
                    self.update()
                else:
                    self.model_changed.emit(self._model)
                event.accept()
                return
            self._editor.setFocus()
        super().mouseReleaseEvent(event)

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        height = self._min_widget_height()
        return QSize(max(1, int(round(width))), max(1, int(round(height))))


# ── 3. 推理过程折叠面板 ──────────────────────────────────────────────────────


class ElReasoningTrace(ElWidget):
    """AI 推理过程折叠面板：标题行 + 可展开步骤时间线。"""

    def __init__(
        self,
        steps=None,
        *,
        title: str = "",
        expanded: bool = False,
        streaming: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.toggled = ElSignal()
        self._steps: list[dict] = []
        self._title = str(title or "")
        self._expanded = bool(expanded)
        self._streaming = bool(streaming)
        self._hover_header = False
        self._layout_cache: dict | None = None
        if steps:
            for item in steps:
                if isinstance(item, dict):
                    self._steps.append({"title": str(item.get("title", "")), "content": str(item.get("content", ""))})
                else:
                    self._steps.append({"title": str(item), "content": ""})
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy = self.sizePolicy()
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)

    # -- 数据与属性 -------------------------------------------------------
    @property
    def steps(self) -> list[dict]:
        return [dict(step) for step in self._steps]

    @property
    def expanded(self) -> bool:
        return self._expanded

    @expanded.setter
    def expanded(self, flag: bool) -> None:
        self._set_expanded(bool(flag), emit=True)

    @property
    def streaming(self) -> bool:
        return self._streaming

    @streaming.setter
    def streaming(self, flag: bool) -> None:
        self._streaming = bool(flag)
        self.update()

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    def add_step(self, title: str, content: str = "") -> dict:
        """追加一个推理步骤。"""
        step = {"title": str(title if title is not None else ""), "content": str(content if content is not None else "")}
        self._steps.append(step)
        self._refresh()
        return step

    def clear(self) -> None:
        self._steps = []
        self._refresh()

    def _set_expanded(self, flag: bool, *, emit: bool) -> None:
        if flag == self._expanded:
            return
        self._expanded = flag
        if emit:
            self.toggled.emit(self._expanded)
        self.updateGeometry()
        self._refresh()

    def toggle(self) -> None:
        """展开 / 收起并发出 ``toggled(expanded)``。"""
        self._set_expanded(not self._expanded, emit=True)

    def _header_title(self) -> str:
        base = self._title or self.locale().text("ai.reasoning.title", "思考过程")
        word = self.locale().text("ai.reasoning.steps", "步")
        return f"{base} · {len(self._steps)} {word}"

    def _summary_text(self) -> str:
        if self._streaming:
            return self.locale().text("ai.reasoning.running", "思考中…")
        return ""

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElReasoningTraceBorderWidth")[0])
        pad = self.token("ElReasoningTracePadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        header_pad = self.token("ElReasoningTraceHeaderPadding")
        arrow_size = float(self.token("ElReasoningTraceArrowSize"))
        title_font = self.make_font(
            "ElReasoningTraceTitleFontSize", int(self.token("ElReasoningTraceTitleFontWeight"))
        )
        title_metrics = QFontMetricsF(title_font)
        summary_font = self.make_font("ElReasoningTraceSummaryFontSize", 400)
        summary_metrics = QFontMetricsF(summary_font)
        dot_size = float(self.token("ElReasoningTraceRunningDotSize"))
        header_h = float(header_pad[1]) + float(header_pad[3]) + max(
            arrow_size, title_metrics.height(), summary_metrics.height(), dot_size
        )
        header_rect = QRectF(inner.left(), inner.top(), inner.width(), header_h)
        result = {
            "height": float(pad[1]) + float(pad[3]) + header_h + bw * 2.0,
            "header_rect": header_rect,
            "header_pad": header_pad,
            "arrow_size": arrow_size,
            "title_font": title_font,
            "title_metrics": title_metrics,
            "summary_font": summary_font,
            "summary_metrics": summary_metrics,
            "dot_size": dot_size,
            "steps": [],
            "line_x": 0.0,
            "line_top": 0.0,
            "line_bottom": 0.0,
            "body_rect": QRectF(),
        }
        if not self._expanded or not self._steps:
            return result
        body_margin = self.token("ElReasoningTraceBodyMargin")
        body_left = inner.left() + float(body_margin[0])
        body_right = inner.right() - float(body_margin[2])
        body_top = header_rect.bottom()
        body_width = max(1.0, body_right - body_left)
        step_margin = float(self.token("ElReasoningTraceStepMargin")[3])
        step_dot = float(self.token("ElReasoningTraceStepDotSize"))
        step_dot_margin = self.token("ElReasoningTraceStepDotMargin")
        step_title_font = self.make_font("ElReasoningTraceStepTitleFontSize", 600)
        step_title_metrics = QFontMetricsF(step_title_font)
        detail_font = self.make_font("ElReasoningTraceStepDetailFontSize", 400)
        detail_metrics = QFontMetricsF(detail_font)
        detail_gap = float(self.token("ElReasoningTraceStepDetailGap")[1])
        text_x = body_left + step_dot + float(step_dot_margin[2])
        text_w = max(1.0, body_right - text_x)
        y = body_top
        step_layouts: list[dict] = []
        for step in self._steps:
            title_h = step_title_metrics.height()
            detail_lines = _wrap_text(step["content"], detail_font, text_w) if step["content"] else []
            detail_h = len(detail_lines) * detail_metrics.lineSpacing()
            content_h = title_h + (detail_gap + detail_h if detail_lines else 0.0)
            row_h = max(float(step_dot_margin[1]) + step_dot, content_h)
            step_layouts.append({
                "step": step,
                "top": y,
                "height": row_h,
                "dot_rect": QRectF(body_left, y + float(step_dot_margin[1]), step_dot, step_dot),
                "title_rect": QRectF(text_x, y, text_w, title_h),
                "detail_rect": QRectF(text_x, y + title_h + detail_gap, text_w, detail_h),
                "title_h": title_h,
                "detail_lines": detail_lines,
                "detail_h": detail_h,
                "detail_line_h": detail_metrics.lineSpacing(),
            })
            y += row_h + step_margin
        body_rect = QRectF(body_left, body_top, body_width, max(0.0, y - body_top - (step_margin if self._steps else 0.0)))
        result["steps"] = step_layouts
        result["body_rect"] = body_rect
        result["line_x"] = body_left + step_dot / 2.0
        if step_layouts:
            result["line_top"] = step_layouts[0]["dot_rect"].center().y()
            result["line_bottom"] = step_layouts[-1]["dot_rect"].center().y()
        result["height"] = (
            float(pad[1])
            + float(pad[3])
            + header_h
            + body_rect.height()
            + float(body_margin[3])
            + bw * 2.0
        )
        result["step_title_font"] = step_title_font
        result["detail_font"] = detail_font
        return result

    def _current_width(self) -> float:
        return float(self.width()) if self.width() > 1 else _preferred_width(self, 15.0)

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElReasoningTraceBorderWidth")[0]),
            radius=float(self.token("ElReasoningTraceRadius")),
        )
        info = self._layout(rect)
        self._layout_cache = info
        header_rect = info["header_rect"]
        if self._hover_header:
            paint_box(
                painter,
                header_rect,
                bg=self.color("FillLight"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElReasoningTraceHeaderRadius")),
            )
        header_pad = info["header_pad"]
        arrow = info["arrow_size"]
        center_y = header_rect.center().y()
        arrow_rect = QRectF(
            header_rect.left() + float(header_pad[0]),
            center_y - arrow / 2.0,
            arrow,
            arrow,
        )
        title_gap = float(self.token("ElReasoningTraceTitleGap")[0])
        title_x = arrow_rect.right() + title_gap
        title_right = header_rect.right() - float(header_pad[2])
        summary_text = self._summary_text()
        summary_x = title_right
        if summary_text:
            summary_gap = float(self.token("ElReasoningTraceSummaryGap")[0])
            dot_size = info["dot_size"]
            dot_margin = self.token("ElReasoningTraceRunningDotMargin")
            summary_w = info["summary_metrics"].horizontalAdvance(summary_text)
            summary_left = title_right - summary_w
            dot_rect = QRectF(
                summary_left - float(dot_margin[2]) - dot_size,
                center_y - dot_size / 2.0,
                dot_size,
                dot_size,
            )
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("Primary")))
            painter.drawEllipse(dot_rect)
            draw_text(
                painter,
                QRectF(summary_left, header_rect.top(), summary_w + 2.0, header_rect.height()),
                summary_text,
                info["summary_font"],
                self.color("Primary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            summary_x = dot_rect.left() - summary_gap
        ElIcons.paint(
            painter,
            arrow_rect,
            "caret-bottom" if self._expanded else "caret-right",
            self.color("TextSecondary"),
        )
        draw_text(
            painter,
            QRectF(title_x, header_rect.top(), max(0.0, summary_x - title_x), header_rect.height()),
            self._header_title(),
            info["title_font"],
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        if not self._expanded or not info["steps"]:
            return
        # 时间线竖线
        if len(info["steps"]) > 1:
            pen = QPen(to_qcolor(self.color("BorderLight")))
            pen.setWidthF(float(self.token("ElReasoningTraceStepDotBorderWidth")[0]))
            painter.setPen(pen)
            painter.drawLine(
                QPointF(info["line_x"], info["line_top"]),
                QPointF(info["line_x"], info["line_bottom"]),
            )
        dot_border = float(self.token("ElReasoningTraceStepDotBorderWidth")[0])
        for index, step_info in enumerate(info["steps"]):
            dot_rect = step_info["dot_rect"]
            painter.setPen(QPen(to_qcolor(self.color("Primary")), dot_border))
            painter.setBrush(to_qcolor(self.color("BgBase")))
            painter.drawEllipse(dot_rect)
            inner_r = max(1.0, dot_rect.width() / 2.0 - dot_border * 1.25)
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("Primary")))
            painter.drawEllipse(dot_rect.center(), inner_r, inner_r)
            draw_text(
                painter,
                step_info["title_rect"],
                step_info["step"]["title"],
                info["step_title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            if step_info["detail_lines"]:
                _draw_wrapped_lines(
                    painter,
                    step_info["detail_lines"],
                    info["detail_font"],
                    self.color("TextSecondary"),
                    step_info["detail_rect"].left(),
                    step_info["detail_rect"].top(),
                    step_info["detail_rect"].width(),
                    step_info["detail_line_h"],
                )

    # -- 交互 -------------------------------------------------------------
    def _header_contains(self, pos: QPointF) -> bool:
        info = self._layout_cache
        if info:
            return info["header_rect"].contains(pos)
        info = self._layout(QRectF(self.rect()))
        return info["header_rect"].contains(pos)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        over = self._header_contains(event.position())
        if over != self._hover_header:
            self._hover_header = over
            self.setCursor(Qt.CursorShape.PointingHandCursor if over else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_header:
            self._hover_header = False
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._header_contains(event.position()):
            self.toggle()
            event.accept()
            return
        super().mouseReleaseEvent(event)


# ── 4. 工具调用卡片 ──────────────────────────────────────────────────────────


class ElToolCallCard(ElWidget):
    """工具调用卡片：展示工具名、状态、耗时、参数与结果。"""

    def __init__(
        self,
        name: str = "",
        *,
        arguments=None,
        result=None,
        status: str = "Pending",
        duration_ms=None,
        expanded: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._name = str(name or "")
        self._arguments = arguments
        self._result = result
        self._status = _normalize_tool_status(status)
        self._duration_ms = duration_ms
        self._expanded = bool(expanded)
        self._hover_header = False
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy = self.sizePolicy()
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)

    # -- 属性 -------------------------------------------------------------
    @property
    def name(self) -> str:
        return self._name

    @name.setter
    def name(self, value: str) -> None:
        self._name = str(value or "")
        self._refresh()

    @property
    def arguments(self):
        return self._arguments

    @arguments.setter
    def arguments(self, value) -> None:
        self._arguments = value
        self._refresh()

    @property
    def result(self):
        return self._result

    @result.setter
    def result(self, value) -> None:
        self._result = value
        self._refresh()

    @property
    def status(self) -> str:
        return self._status

    @status.setter
    def status(self, value) -> None:
        self._status = _normalize_tool_status(value)
        self._refresh()

    @property
    def duration_ms(self):
        return self._duration_ms

    @duration_ms.setter
    def duration_ms(self, value) -> None:
        self._duration_ms = value
        self._refresh()

    @property
    def expanded(self) -> bool:
        return self._expanded

    @expanded.setter
    def expanded(self, flag: bool) -> None:
        flag = bool(flag)
        if flag == self._expanded:
            return
        self._expanded = flag
        self.updateGeometry()
        self._refresh()

    def set_result(self, result, status: str = "Success") -> None:
        """设置工具结果与状态并触发 ``changed``。"""
        self._result = result
        self._status = _normalize_tool_status(status)
        self.updateGeometry()
        self._refresh()
        self.changed.emit()

    def toggle(self) -> None:
        """展开 / 收起详情并触发 ``changed``。"""
        self._expanded = not self._expanded
        self.updateGeometry()
        self._refresh()
        self.changed.emit()

    def _arguments_text(self) -> str:
        value = self._arguments
        if value is None:
            return ""
        if isinstance(value, str):
            return value
        try:
            return json.dumps(value, ensure_ascii=False, indent=2)
        except (TypeError, ValueError):
            return str(value)

    def _result_text(self) -> str:
        value = self._result
        if value is None:
            return ""
        if isinstance(value, str):
            return value
        try:
            return json.dumps(value, ensure_ascii=False, indent=2)
        except (TypeError, ValueError):
            return str(value)

    def _status_label(self) -> str:
        mapping = {
            "Pending": self.locale().text("ai.toolCall.pending", "等待中"),
            "Running": self.locale().text("ai.toolCall.running", "运行中"),
            "Success": self.locale().text("ai.toolCall.success", "成功"),
            "Error": self.locale().text("ai.toolCall.error", "失败"),
        }
        return mapping.get(self._status, self._status)

    def _status_color_name(self) -> str:
        return {"Pending": "Info", "Running": "Primary", "Success": "Success", "Error": "Danger"}.get(
            self._status, "Info"
        )

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElToolCallCardBorderWidth")[0])
        pad = self.token("ElToolCallCardPadding")
        card_pad = self.token("ElToolCallCardCardPadding")
        inner = rect.adjusted(bw + float(pad[0]) + float(card_pad[0]), bw + float(pad[1]) + float(card_pad[1]), -(bw + float(pad[2]) + float(card_pad[2])), -(bw + float(pad[3]) + float(card_pad[3])))
        header_pad = self.token("ElToolCallCardHeaderPadding")
        arrow_size = float(self.token("ElToolCallCardArrowSize"))
        name_font = self.make_font("ElToolCallCardNameFontSize", int(self.token("ElToolCallCardNameFontWeight")))
        name_metrics = QFontMetricsF(name_font)
        summary_font = self.make_font("ElToolCallCardSummaryFontSize", 400)
        status_font = self.make_font("ElToolCallCardStatusFontSize", 400)
        status_metrics = QFontMetricsF(status_font)
        duration_font = self.make_font("ElToolCallCardDurationFontSize", 400)
        duration_metrics = QFontMetricsF(duration_font)
        dot_size = float(self.token("ElToolCallCardStatusDotSize"))
        status_text = self._status_label()
        duration_text = _format_duration(self._duration_ms) if self._duration_ms is not None else ""
        icon_size = min(name_metrics.height(), float(self.token("ElControlHeightSmall")))
        header_h = float(header_pad[1]) + float(header_pad[3]) + max(
            arrow_size,
            name_metrics.height(),
            status_metrics.height(),
            duration_metrics.height(),
            icon_size,
        )
        header_rect = QRectF(inner.left(), inner.top(), inner.width(), header_h)
        result = {
            "height": float(pad[1]) + float(pad[3]) + float(card_pad[1]) + float(card_pad[3]) + header_h + bw * 2.0,
            "header_rect": header_rect,
            "sections": [],
        }
        if self._expanded:
            body_margin = self.token("ElToolCallCardBodyMargin")
            body_left = inner.left() + float(body_margin[0])
            body_right = inner.right() - float(body_margin[2])
            body_width = max(1.0, body_right - body_left)
            label_font = self.make_font("ElToolCallCardLabelFontSize", 400)
            label_metrics = QFontMetricsF(label_font)
            label_margin = float(self.token("ElToolCallCardLabelMargin")[3])
            code_font = self.make_font("ElToolCallCardCodeFontSize", 400, family_token="ElFontFamilyMono")
            code_metrics = QFontMetricsF(code_font)
            code_pad = self.token("ElToolCallCardCodePadding")
            code_radius = float(self.token("ElToolCallCardCodeRadius"))
            section_margin = float(self.token("ElToolCallCardSectionMargin")[3])
            y = header_rect.bottom()
            sections: list[dict] = []
            entries = [
                (self.locale().text("ai.toolCall.arguments", "参数"), self._arguments_text()),
                (self.locale().text("ai.toolCall.result", "结果"), self._result_text()),
            ]
            for label, text in entries:
                if not text:
                    continue
                label_h = label_metrics.height()
                code_w = max(1.0, body_width - float(code_pad[0]) - float(code_pad[2]))
                lines = _wrap_text(text, code_font, code_w)
                code_h = float(code_pad[1]) + float(code_pad[3]) + len(lines) * code_metrics.lineSpacing()
                sections.append({
                    "label": label,
                    "label_rect": QRectF(body_left, y, body_width, label_h),
                    "label_font": label_font,
                    "code_rect": QRectF(body_left, y + label_h + label_margin, body_width, code_h),
                    "lines": lines,
                    "code_font": code_font,
                    "line_h": code_metrics.lineSpacing(),
                    "code_pad": code_pad,
                    "code_radius": code_radius,
                })
                y += label_h + label_margin + code_h + section_margin
            result["sections"] = sections
            body_h = max(0.0, y - header_rect.bottom() - (section_margin if sections else 0.0))
            result["height"] += body_h + float(body_margin[3])
        return result

    def _current_width(self) -> float:
        return float(self.width()) if self.width() > 1 else _preferred_width(self, 15.0)

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElToolCallCardBorderWidth")[0]),
            radius=float(self.token("ElToolCallCardRadius")),
        )
        info = self._layout(rect)
        header_rect = info["header_rect"]
        paint_box(
            painter,
            header_rect,
            bg=self.color("FillDark" if self._hover_header else "FillLight"),
            border=None,
            border_width=0.0,
            radius=float(self.token("ElToolCallCardHeaderRadius")),
        )
        header_pad = self.token("ElToolCallCardHeaderPadding")
        name_font = self.make_font("ElToolCallCardNameFontSize", int(self.token("ElToolCallCardNameFontWeight")))
        name_metrics = QFontMetricsF(name_font)
        summary_font = self.make_font("ElToolCallCardSummaryFontSize", 400)
        status_font = self.make_font("ElToolCallCardStatusFontSize", 400)
        status_metrics = QFontMetricsF(status_font)
        duration_font = self.make_font("ElToolCallCardDurationFontSize", 400)
        duration_metrics = QFontMetricsF(duration_font)
        arrow_size = float(self.token("ElToolCallCardArrowSize"))
        dot_size = float(self.token("ElToolCallCardStatusDotSize"))
        center_y = header_rect.center().y()
        right = header_rect.right() - float(header_pad[2])

        arrow_rect = QRectF(right - arrow_size, center_y - arrow_size / 2.0, arrow_size, arrow_size)
        right = arrow_rect.left()
        duration_text = _format_duration(self._duration_ms) if self._duration_ms is not None else ""
        if duration_text:
            duration_w = duration_metrics.horizontalAdvance(duration_text)
            right -= float(self.token("ElToolCallCardDurationGap")[0])
            draw_text(
                painter,
                QRectF(right - duration_w, header_rect.top(), duration_w + 2.0, header_rect.height()),
                duration_text,
                duration_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
            right -= duration_w
        status_text = self._status_label()
        status_color = self.color(self._status_color_name())
        status_w = status_metrics.horizontalAdvance(status_text)
        right -= float(self.token("ElToolCallCardStatusGap")[0])
        text_rect = QRectF(right - status_w, header_rect.top(), status_w + 2.0, header_rect.height())
        draw_text(
            painter,
            text_rect,
            status_text,
            status_font,
            status_color,
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        right -= status_w
        dot_margin = float(self.token("ElToolCallCardStatusDotMargin")[2])
        dot_rect = QRectF(right - dot_margin - dot_size, center_y - dot_size / 2.0, dot_size, dot_size)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(to_qcolor(status_color))
        painter.drawEllipse(dot_rect)
        right -= dot_margin + dot_size

        # 左侧图标 + 名称 + 摘要
        icon_size = min(name_metrics.height(), float(self.token("ElControlHeightSmall")))
        left = header_rect.left() + float(header_pad[0])
        icon_rect = QRectF(left, center_y - icon_size / 2.0, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, "tools", self.color("TextSecondary"))
        name_x = icon_rect.right() + float(self.token("ElToolCallCardNameGap")[0])
        name_text = self._name or self.locale().text("ai.toolCall.unnamed", "工具调用")
        name_w = min(name_metrics.horizontalAdvance(name_text), max(0.0, right - name_x))
        draw_text(
            painter,
            QRectF(name_x, header_rect.top(), max(0.0, name_w), header_rect.height()),
            name_text,
            name_font,
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        summary_x = name_x + name_w + float(self.token("ElToolCallCardSummaryGap")[0])
        summary_text = self._arguments_text().replace("\n", " ")
        if summary_x < right and summary_text:
            draw_text(
                painter,
                QRectF(summary_x, header_rect.top(), max(0.0, right - summary_x), header_rect.height()),
                summary_text,
                summary_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        ElIcons.paint(
            painter,
            arrow_rect,
            "caret-bottom" if self._expanded else "caret-right",
            self.color("TextSecondary"),
        )

        for section in info["sections"]:
            draw_text(
                painter,
                section["label_rect"],
                section["label"],
                section["label_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
            code_rect = section["code_rect"]
            paint_box(
                painter,
                code_rect,
                bg=self.color("FillLight"),
                border=None,
                border_width=0.0,
                radius=float(section["code_radius"]),
            )
            _draw_wrapped_lines(
                painter,
                section["lines"],
                section["code_font"],
                self.color("TextRegular"),
                code_rect.left() + float(section["code_pad"][0]),
                code_rect.top() + float(section["code_pad"][1]),
                max(0.0, code_rect.width() - float(section["code_pad"][0]) - float(section["code_pad"][2])),
                section["line_h"],
            )

    # -- 交互 -------------------------------------------------------------
    def _header_contains(self, pos: QPointF) -> bool:
        return self._layout(QRectF(self.rect()))["header_rect"].contains(pos)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        over = self._header_contains(event.position())
        if over != self._hover_header:
            self._hover_header = over
            self.setCursor(Qt.CursorShape.PointingHandCursor if over else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_header:
            self._hover_header = False
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self._header_contains(event.position()):
            self.toggle()
            event.accept()
            return
        super().mouseReleaseEvent(event)


# ── 5. 代码差异视图 ──────────────────────────────────────────────────────────


def _to_lines(value) -> list[str]:
    if value is None:
        return []
    if isinstance(value, str):
        return value.splitlines()
    return [str(line) for line in value]


class ElDiffView(ElWidget):
    """代码差异视图（基于 ``difflib`` 的行级 unified diff）。"""

    def __init__(
        self,
        old_text="",
        new_text="",
        *,
        filename: str = "",
        language: str = "",
        unified: bool = True,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._filename = str(filename or "")
        self._language = str(language or "")
        self._unified = bool(unified)
        self._old_lines: list[str] = []
        self._new_lines: list[str] = []
        self._diff: list[tuple[str, int | None, int | None, str]] = []
        self._scroll = 0.0
        self._content_height = 0.0
        self._view_height = 0.0
        self._added = 0
        self._removed = 0
        self._hover = False
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        self.set_diff(old_text, new_text)

    # -- 数据 -------------------------------------------------------------
    @property
    def diff_lines(self) -> list[tuple[str, int | None, int | None, str]]:
        """行级差异列表：``(type, old_no, new_no, text)``，type 为 add / del / equal。"""
        return list(self._diff)

    @property
    def filename(self) -> str:
        return self._filename

    @filename.setter
    def filename(self, value: str) -> None:
        self._filename = str(value or "")
        self._refresh()

    @property
    def language(self) -> str:
        return self._language

    @language.setter
    def language(self, value: str) -> None:
        self._language = str(value or "")
        self._refresh()

    @property
    def unified(self) -> bool:
        return self._unified

    @unified.setter
    def unified(self, flag: bool) -> None:
        self._unified = bool(flag)
        self._refresh()

    @property
    def added_count(self) -> int:
        return self._added

    @property
    def removed_count(self) -> int:
        return self._removed

    def set_diff(self, old_lines, new_lines) -> None:
        """用新 / 旧行列表（或字符串）重新计算差异并刷新。"""
        import difflib

        self._old_lines = _to_lines(old_lines)
        self._new_lines = _to_lines(new_lines)
        matcher = difflib.SequenceMatcher(None, self._old_lines, self._new_lines, autojunk=False)
        diff: list[tuple[str, int | None, int | None, str]] = []
        added = 0
        removed = 0
        for tag, i1, i2, j1, j2 in matcher.get_opcodes():
            if tag == "equal":
                for offset in range(i2 - i1):
                    diff.append(("equal", i1 + offset + 1, j1 + offset + 1, self._old_lines[i1 + offset]))
            elif tag == "delete":
                for offset in range(i2 - i1):
                    diff.append(("del", i1 + offset + 1, None, self._old_lines[i1 + offset]))
                    removed += 1
            elif tag == "insert":
                for offset in range(j2 - j1):
                    diff.append(("add", None, j1 + offset + 1, self._new_lines[j1 + offset]))
                    added += 1
            elif tag == "replace":
                for offset in range(i2 - i1):
                    diff.append(("del", i1 + offset + 1, None, self._old_lines[i1 + offset]))
                    removed += 1
                for offset in range(j2 - j1):
                    diff.append(("add", None, j1 + offset + 1, self._new_lines[j1 + offset]))
                    added += 1
        self._diff = diff
        self._added = added
        self._removed = removed
        self._scroll = 0.0
        self._refresh()

    def set_text(self, old_text: str, new_text: str) -> None:
        """用两段完整文本重新计算差异。"""
        self.set_diff(old_text, new_text)

    # -- 布局 -------------------------------------------------------------
    def _mono_font(self):
        return self.make_font("ElDiffViewLineFontSize", 400, family_token="ElFontFamilyMono")

    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElDiffViewBlockBorderWidth")[0])
        pad = self.token("ElDiffViewPadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        header_pad = self.token("ElDiffViewHeaderPadding")
        title_font = self.make_font("ElDiffViewTitleFontSize", int(self.token("ElDiffViewTitleFontWeight")))
        title_metrics = QFontMetricsF(title_font)
        summary_font = self.make_font("ElDiffViewSummaryFontSize", 400)
        header_h = float(header_pad[1]) + float(header_pad[3]) + title_metrics.height()
        header_rect = QRectF(inner.left(), inner.top(), inner.width(), header_h)
        mono_font = self._mono_font()
        mono_metrics = QFontMetricsF(mono_font)
        line_h = mono_metrics.lineSpacing()
        prefix_w = float(self.token("ElDiffViewPrefixWidth"))
        max_no = 1
        for _kind, old_no, new_no, _text in self._diff:
            if old_no is not None:
                max_no = max(max_no, old_no)
            if new_no is not None:
                max_no = max(max_no, new_no)
        digit_w = mono_metrics.horizontalAdvance("0")
        num_w = max(prefix_w, digit_w * len(str(max_no)) + float(self.token("ElSpacingSm")))
        lines_rect = QRectF(inner.left(), header_rect.bottom(), inner.width(), max(0.0, inner.height() - header_h))
        content_h = len(self._diff) * line_h
        total_h = float(pad[1]) + float(pad[3]) + header_h + content_h + bw * 2.0
        return {
            "inner": inner,
            "header_rect": header_rect,
            "header_pad": header_pad,
            "title_font": title_font,
            "summary_font": summary_font,
            "lines_rect": lines_rect,
            "line_h": line_h,
            "mono_font": mono_font,
            "mono_metrics": mono_metrics,
            "prefix_w": prefix_w,
            "num_w": num_w,
            "content_h": content_h,
            "total_height": total_h,
        }

    def _preferred_height(self, width: float) -> float:
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        cap = float(self.token("ElControlHeightDefault")) * 9.0 + info["header_rect"].height()
        minimum = float(self.token("ElControlHeightDefault")) * 4.0
        return max(minimum, min(info["total_height"], cap))

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        return QSize(int(round(width)), max(1, int(round(self._preferred_height(width)))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        return max(1, int(round(self._preferred_height(float(width)))))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElDiffViewBlockBorderWidth")[0]),
            radius=float(self.token("ElDiffViewBlockRadius")),
        )
        info = self._layout(rect)
        header_rect = info["header_rect"]
        header_pad = info["header_pad"]
        title = self._filename or self.locale().text("ai.diffView.title", "差异")
        if self._language:
            title = f"{title} · {self._language}"
        center_y = header_rect.center().y()
        # 右侧统计
        summary_font = info["summary_font"]
        summary_metrics = QFontMetricsF(summary_font)
        plus_text = f"+{self._added}"
        minus_text = f"-{self._removed}"
        gap = float(self.token("ElDiffViewSummaryGap")[0])
        minus_w = summary_metrics.horizontalAdvance(minus_text)
        plus_w = summary_metrics.horizontalAdvance(plus_text)
        right = header_rect.right() - float(header_pad[2])
        draw_text(
            painter,
            QRectF(right - minus_w, header_rect.top(), minus_w + 2.0, header_rect.height()),
            minus_text,
            summary_font,
            self.color("Danger"),
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        right -= minus_w + gap
        draw_text(
            painter,
            QRectF(right - plus_w, header_rect.top(), plus_w + 2.0, header_rect.height()),
            plus_text,
            summary_font,
            self.color("Success"),
            align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
        )
        right -= plus_w
        draw_text(
            painter,
            QRectF(
                header_rect.left() + float(header_pad[0]),
                header_rect.top(),
                max(0.0, right - header_rect.left() - float(header_pad[0]) - gap),
                header_rect.height(),
            ),
            title,
            info["title_font"],
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        # 表头分隔线
        pen = QPen(to_qcolor(self.color("BorderLight")))
        pen.setWidthF(float(self.token("ElDiffViewBlockBorderWidth")[0]))
        painter.setPen(pen)
        painter.drawLine(
            QPointF(info["inner"].left(), header_rect.bottom()),
            QPointF(info["inner"].right(), header_rect.bottom()),
        )
        lines_rect = info["lines_rect"]
        if lines_rect.width() <= 1 or lines_rect.height() <= 1:
            return
        if not self._diff:
            draw_text(
                painter,
                lines_rect,
                self.locale().text("ai.diffView.empty", "无差异"),
                self.make_font("ElDiffViewLineFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        line_h = info["line_h"]
        self._content_height = info["content_h"]
        self._view_height = lines_rect.height()
        max_scroll = max(0.0, self._content_height - self._view_height)
        self._scroll = max(0.0, min(max_scroll, self._scroll))
        painter.save()
        painter.setClipRect(lines_rect)
        painter.translate(lines_rect.left(), lines_rect.top() - self._scroll)
        mono_font = info["mono_font"]
        prefix_w = info["prefix_w"]
        num_w = info["num_w"]
        content_x = num_w * 2.0 + prefix_w
        content_w = max(0.0, lines_rect.width() - content_x - float(self.token("ElSpacingSm")))
        first = max(0, int(self._scroll // line_h))
        last = min(len(self._diff), int((self._scroll + self._view_height) // line_h) + 2)
        for index in range(first, last):
            kind, old_no, new_no, text = self._diff[index]
            y = index * line_h
            if kind == "add":
                painter.fillRect(QRectF(0.0, y, lines_rect.width(), line_h), to_qcolor(self.color("SuccessLight9")))
            elif kind == "del":
                painter.fillRect(QRectF(0.0, y, lines_rect.width(), line_h), to_qcolor(self.color("DangerLight9")))
            number_color = self.color("TextSecondary")
            if old_no is not None:
                draw_text(
                    painter,
                    QRectF(0.0, y, num_w - float(self.token("ElSpacingXs")), line_h),
                    str(old_no),
                    mono_font,
                    number_color,
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
            if new_no is not None:
                draw_text(
                    painter,
                    QRectF(num_w, y, num_w - float(self.token("ElSpacingXs")), line_h),
                    str(new_no),
                    mono_font,
                    number_color,
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
            prefix = "+" if kind == "add" else "-" if kind == "del" else " "
            prefix_color = self.color("Success" if kind == "add" else "Danger" if kind == "del" else "TextSecondary")
            draw_text(
                painter,
                QRectF(num_w * 2.0, y, prefix_w, line_h),
                prefix,
                mono_font,
                prefix_color,
                align=Qt.AlignmentFlag.AlignCenter,
            )
            text_color = self.color("Success" if kind == "add" else "Danger" if kind == "del" else "TextRegular")
            draw_text(
                painter,
                QRectF(content_x, y, max(0.0, content_w), line_h),
                text,
                mono_font,
                text_color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        painter.restore()
        if self._content_height > self._view_height + 0.5:
            bar_w = max(2.0, float(self.token("ElSpacingXs")))
            thumb_h = max(float(self.token("ElSpacingLg")), self._view_height * self._view_height / self._content_height)
            ratio = self._scroll / max(1.0, self._content_height - self._view_height)
            bar_x = lines_rect.right() - bar_w
            bar_y = lines_rect.top() + (self._view_height - thumb_h) * ratio
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("TextDisabled")))
            painter.drawRoundedRect(QRectF(bar_x, bar_y, bar_w, thumb_h), bar_w / 2.0, bar_w / 2.0)

    # -- 交互 -------------------------------------------------------------
    def wheelEvent(self, event) -> None:  # noqa: N802
        if self._content_height > self._view_height + 0.5:
            line_h = QFontMetricsF(self._mono_font()).lineSpacing()
            self._scroll += -event.angleDelta().y() / 120.0 * line_h * 3.0
            max_scroll = max(0.0, self._content_height - self._view_height)
            self._scroll = max(0.0, min(max_scroll, self._scroll))
            self.update()
            event.accept()
            return
        super().wheelEvent(event)


# ── 6. 引用列表 ──────────────────────────────────────────────────────────────


class ElCitationList(ElWidget):
    """引用列表：编号徽标、标题、来源与两行摘要，支持点击回调。"""

    def __init__(self, citations=None, parent=None) -> None:
        super().__init__(parent)
        self.cite_clicked = ElSignal()
        self.changed = ElSignal()
        self._citations: list[dict] = []
        self._hover_index = -1
        self._item_rects: list[tuple[int, QRectF]] = []
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        if citations:
            for entry in citations:
                self._citations.append(self._normalize_citation(entry, len(self._citations) + 1))

    # -- 数据 -------------------------------------------------------------
    @staticmethod
    def _normalize_citation(item, default_index: int) -> dict:
        if isinstance(item, dict):
            index = item.get("index", default_index)
            title = item.get("title", "")
            source = item.get("source", item.get("url", ""))
            snippet = item.get("snippet", item.get("summary", ""))
            page = item.get("page")
        elif isinstance(item, (tuple, list)) and item:
            index = default_index
            title = item[0] if len(item) > 0 else ""
            source = item[1] if len(item) > 1 else ""
            snippet = item[2] if len(item) > 2 else ""
            page = item[3] if len(item) > 3 else None
        elif hasattr(item, "title"):
            index = getattr(item, "index", default_index)
            title = getattr(item, "title", "")
            source = getattr(item, "source", "") or getattr(item, "url", "")
            snippet = getattr(item, "snippet", "")
            page = getattr(item, "page", None)
        else:
            index = default_index
            title = str(item)
            source = ""
            snippet = ""
            page = None
        return {
            "index": index,
            "title": str(title or ""),
            "source": str(source or ""),
            "snippet": str(snippet or ""),
            "page": page,
        }

    @property
    def citations(self) -> list[dict]:
        return [dict(citation) for citation in self._citations]

    @citations.setter
    def citations(self, values) -> None:
        self.set_citations(values)

    def set_citations(self, citations) -> None:
        """替换全部引用数据。"""
        normalized: list[dict] = []
        for entry in citations or []:
            normalized.append(self._normalize_citation(entry, len(normalized) + 1))
        self._citations = normalized
        self._hover_index = -1
        self._item_rects = []
        self.changed.emit()
        self._refresh()

    def add_citation(self, citation=None, **kwargs) -> dict:
        """追加一条引用（支持 dict / 位置参数或关键字参数）。"""
        if isinstance(citation, dict):
            payload = dict(citation)
            payload.update(kwargs)
        elif citation is None:
            payload = dict(kwargs)
        elif isinstance(citation, str):
            payload = {"title": citation}
            payload.update(kwargs)
        else:
            payload = {"title": str(citation)}
            payload.update(kwargs)
        item = self._normalize_citation(payload, len(self._citations) + 1)
        self._citations.append(item)
        self._item_rects = []
        self.changed.emit()
        self._refresh()
        return dict(item)

    def clear(self) -> None:
        self._citations = []
        self._hover_index = -1
        self._item_rects = []
        self.changed.emit()
        self._refresh()

    # -- 布局 -------------------------------------------------------------
    def _fonts(self):
        title_font = self.make_font("ElFontSizeSmall", 500)
        meta_font = self.make_font("ElFontSizeExtraSmall", 400)
        snippet_font = self.make_font("ElFontSizeExtraSmall", 400)
        return title_font, meta_font, snippet_font

    def _layout(self, rect: QRectF) -> dict:
        outer_pad = self.token("ElCitationListPadding")
        item_margin = float(self.token("ElCitationListItemMargin")[3])
        item_pad = self.token("ElCitationListItemPadding")
        title_font, meta_font, snippet_font = self._fonts()
        title_metrics = QFontMetricsF(title_font)
        meta_metrics = QFontMetricsF(meta_font)
        snippet_metrics = QFontMetricsF(snippet_font)
        badge_size = float(self.token("ElControlHeightSmall"))
        gap = float(self.token("ElSpacingSm"))
        y = rect.top() + float(outer_pad[1])
        left = rect.left() + float(outer_pad[0])
        width = max(1.0, rect.width() - float(outer_pad[0]) - float(outer_pad[2]))
        items: list[dict] = []
        for position, citation in enumerate(self._citations):
            item_rect = QRectF(left, y, width, 0.0)
            badge_rect = QRectF(left + float(item_pad[0]), y + float(item_pad[1]), badge_size, badge_size)
            content_left = badge_rect.right() + gap
            content_w = max(1.0, item_rect.right() - float(item_pad[2]) - content_left)
            cursor_y = y + float(item_pad[1])
            title_font_local = title_font
            title_text = citation["title"] or self.locale().text("ai.citation.untitled", "未命名引用")
            title_h = title_metrics.height()
            title_rect = QRectF(content_left, cursor_y, content_w, title_h)
            cursor_y += title_h
            meta_parts: list[str] = []
            if citation["page"] is not None and str(citation["page"]) != "":
                meta_parts.append(
                    f"第 {citation['page']} 页" if _is_zh(self) else f"p. {citation['page']}"
                )
            if citation["source"]:
                meta_parts.append(citation["source"])
            meta_text = " · ".join(meta_parts)
            meta_h = meta_metrics.height() if meta_text else 0.0
            meta_rect = QRectF(content_left, cursor_y, content_w, meta_h)
            if meta_text:
                cursor_y += meta_h
            snippet_lines = _wrap_text(citation["snippet"], snippet_font, content_w) if citation["snippet"] else []
            snippet_h = len(snippet_lines) * snippet_metrics.lineSpacing()
            snippet_rect = QRectF(content_left, cursor_y, content_w, snippet_h)
            content_h = title_h + meta_h + snippet_h
            item_h = float(item_pad[1]) + float(item_pad[3]) + max(badge_size, content_h)
            item_rect.setHeight(item_h)
            items.append({
                "position": position,
                "citation": citation,
                "rect": item_rect,
                "badge_rect": badge_rect,
                "title_rect": title_rect,
                "title_text": title_text,
                "meta_rect": meta_rect,
                "meta_text": meta_text,
                "snippet_lines": snippet_lines,
                "snippet_rect": snippet_rect,
                "snippet_line_h": snippet_metrics.lineSpacing(),
            })
            y += item_h + item_margin
        if items:
            y -= item_margin
        total_h = y - rect.top() + float(outer_pad[3])
        return {
            "height": max(total_h, float(outer_pad[1]) + float(outer_pad[3])),
            "items": items,
            "title_font": title_font,
            "meta_font": meta_font,
            "snippet_font": snippet_font,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        info = self._layout(rect)
        self._item_rects = [(item["position"], item["rect"]) for item in info["items"]]
        if not info["items"]:
            return
        item_radius = float(self.token("ElCitationListItemRadius"))
        border_w = float(self.token("ElCardBorderWidth")[0])
        gap = float(self.token("ElSpacingSm"))
        for item in info["items"]:
            hovered = item["position"] == self._hover_index
            paint_box(
                painter,
                item["rect"],
                bg=self.color("FillLight" if hovered else "BgBase"),
                border=self.color("PrimaryLight5" if hovered else "BorderLight"),
                border_width=border_w,
                radius=item_radius,
            )
            badge_rect = item["badge_rect"]
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("PrimaryLight9")))
            painter.drawRoundedRect(badge_rect, badge_rect.width() / 2.0, badge_rect.width() / 2.0)
            badge_font = self.make_font("ElFontSizeExtraSmall", 600)
            draw_text(
                painter,
                badge_rect,
                str(item["citation"]["index"]),
                badge_font,
                self.color("Primary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            draw_text(
                painter,
                item["title_rect"],
                item["title_text"],
                info["title_font"],
                self.color("Primary" if hovered else "TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            if item["meta_text"]:
                draw_text(
                    painter,
                    item["meta_rect"],
                    item["meta_text"],
                    info["meta_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
            if item["snippet_lines"]:
                _draw_wrapped_lines(
                    painter,
                    item["snippet_lines"],
                    info["snippet_font"],
                    self.color("TextSecondary"),
                    item["snippet_rect"].left(),
                    item["snippet_rect"].top(),
                    item["snippet_rect"].width(),
                    item["snippet_line_h"],
                    max_lines=2,
                    elide_last=True,
                )

    # -- 交互 -------------------------------------------------------------
    def _index_at(self, pos: QPointF) -> int:
        if not self._item_rects and self._citations:
            info = self._layout(QRectF(self.rect()))
            self._item_rects = [(item["position"], item["rect"]) for item in info["items"]]
        for position, rect in self._item_rects:
            if rect.contains(pos):
                return position
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.setCursor(Qt.CursorShape.PointingHandCursor if index >= 0 else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._index_at(event.position())
            if 0 <= index < len(self._citations):
                self.cite_clicked.emit(self._citations[index]["index"])
                event.accept()
                return
        super().mouseReleaseEvent(event)


# ── 7. 产物卡片 ──────────────────────────────────────────────────────────────


class ElArtifactCard(ElWidget):
    """产物卡片：类型图标、标题、文件名 / 大小、描述与操作按钮。"""

    _TYPE_ICONS = {
        "File": "document",
        "Code": "files",
        "Image": "picture",
        "Document": "document",
    }

    def __init__(
        self,
        title: str = "",
        *,
        filename: str = "",
        artifact_type: str = "File",
        size_bytes=None,
        description: str = "",
        actions=None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.clicked = ElSignal()
        self.action_clicked = ElSignal()
        self._title = str(title or "")
        self._filename = str(filename or "")
        self._artifact_type = self._normalize_type(artifact_type)
        self._size_bytes = size_bytes
        self._description = str(description or "")
        self._actions: list[str] = [str(action) for action in (actions or [])]
        self._hover_action = -1
        self._action_rects: list[tuple[int, QRectF]] = []
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        self.setCursor(Qt.CursorShape.PointingHandCursor)

    @staticmethod
    def _normalize_type(value) -> str:
        text = str(value or "File").strip().lower()
        mapping = {"file": "File", "code": "Code", "image": "Image", "document": "Document", "doc": "Document"}
        return mapping.get(text, "File")

    # -- 属性 -------------------------------------------------------------
    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def filename(self) -> str:
        return self._filename

    @filename.setter
    def filename(self, value: str) -> None:
        self._filename = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def artifact_type(self) -> str:
        return self._artifact_type

    @artifact_type.setter
    def artifact_type(self, value: str) -> None:
        self._artifact_type = self._normalize_type(value)
        self.updateGeometry()
        self._refresh()

    @property
    def size_bytes(self):
        return self._size_bytes

    @size_bytes.setter
    def size_bytes(self, value) -> None:
        self._size_bytes = value
        self.updateGeometry()
        self._refresh()

    @property
    def description(self) -> str:
        return self._description

    @description.setter
    def description(self, value: str) -> None:
        self._description = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def actions(self) -> list[str]:
        return list(self._actions)

    @actions.setter
    def actions(self, values) -> None:
        self._actions = [str(action) for action in (values or [])]
        self._action_rects = []
        self.updateGeometry()
        self._refresh()

    def set_artifact(
        self,
        title=None,
        filename=None,
        artifact_type=None,
        size_bytes=None,
        description=None,
        actions=None,
    ) -> None:
        """批量更新产物信息（未传入的字段保持不变）。"""
        if title is not None:
            self._title = str(title)
        if filename is not None:
            self._filename = str(filename)
        if artifact_type is not None:
            self._artifact_type = self._normalize_type(artifact_type)
        if size_bytes is not None:
            self._size_bytes = size_bytes
        if description is not None:
            self._description = str(description)
        if actions is not None:
            self._actions = [str(action) for action in actions]
        self._action_rects = []
        self.updateGeometry()
        self._refresh()

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElArtifactCardBorderWidth")[0])
        pad = self.token("ElArtifactCardPadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        y = inner.top()
        badge_font = self.make_font(
            "ElArtifactCardBadgeFontSize", int(self.token("ElArtifactCardBadgeFontWeight"))
        )
        badge_metrics = QFontMetricsF(badge_font)
        badge_pad = self.token("ElArtifactCardBadgePadding")
        badge_text = self._artifact_type
        badge_w = float(badge_pad[0]) + float(badge_pad[2]) + badge_metrics.horizontalAdvance(badge_text)
        badge_h = float(self.token("ElArtifactCardBadgeHeight"))
        badge_rect = QRectF(inner.right() - badge_w, y + float(pad[1]) * 0.0, badge_w, badge_h)
        icon_box = float(self.token("ElControlHeightDefault"))
        icon_rect = QRectF(inner.left(), y, icon_box, icon_box)
        top_row_h = max(icon_box, badge_h)
        y += top_row_h
        title_font = self.make_font(
            "ElArtifactCardTitleFontSize", int(self.token("ElArtifactCardTitleFontWeight"))
        )
        title_metrics = QFontMetricsF(title_font)
        y += float(self.token("ElArtifactCardTitleMargin")[1])
        title_h = title_metrics.height()
        title_rect = QRectF(inner.left(), y, inner.width(), title_h)
        y += title_h
        subtitle_font = self.make_font("ElArtifactCardSubtitleFontSize", 400)
        subtitle_metrics = QFontMetricsF(subtitle_font)
        subtitle_parts = [part for part in (self._filename, _format_size(self._size_bytes)) if part]
        subtitle_text = " · ".join(subtitle_parts)
        subtitle_h = subtitle_metrics.height() if subtitle_text else 0.0
        subtitle_rect = QRectF(inner.left(), y + float(self.token("ElArtifactCardSubtitleMargin")[1]), inner.width(), subtitle_h)
        if subtitle_text:
            y += float(self.token("ElArtifactCardSubtitleMargin")[1]) + subtitle_h
        # 描述块
        preview_rect = QRectF()
        preview_lines: list[str] = []
        preview_font = self.make_font("ElArtifactCardPreviewFontSize", 400)
        preview_metrics = QFontMetricsF(preview_font)
        preview_pad = self.token("ElArtifactCardPreviewPadding")
        preview_line_h = preview_metrics.lineSpacing()
        if self._description:
            y += float(self.token("ElArtifactCardPreviewMargin")[1])
            preview_w = max(1.0, inner.width() - float(preview_pad[0]) - float(preview_pad[2]))
            preview_lines = _wrap_text(self._description, preview_font, preview_w)
            preview_h = float(preview_pad[1]) + float(preview_pad[3]) + len(preview_lines) * preview_line_h
            preview_rect = QRectF(inner.left(), y, inner.width(), preview_h)
            y += preview_h
        # 操作按钮
        action_font = self.make_font("ElArtifactCardActionFontSize", 400)
        action_metrics = QFontMetricsF(action_font)
        action_h = float(self.token("ElArtifactCardActionHeight"))
        action_pad = self.token("ElArtifactCardActionPadding")
        action_rects: list[dict] = []
        if self._actions:
            action_y = y + float(self.token("ElArtifactCardFooterMargin")[1])
            if rect.height() > 0:
                action_y = max(action_y, inner.bottom() - action_h)
            x = inner.left()
            gap = float(self.token("ElSpacingSm"))
            for index, label in enumerate(self._actions):
                width = float(action_pad[0]) + float(action_pad[2]) + action_metrics.horizontalAdvance(label)
                action_rects.append({"index": index, "label": label, "rect": QRectF(x, action_y, width, action_h)})
                x += width + gap
            y = action_y + action_h
        total_h = y - rect.top() + float(pad[3]) + bw
        return {
            "inner": inner,
            "badge_rect": badge_rect,
            "badge_text": badge_text,
            "badge_font": badge_font,
            "icon_rect": icon_rect,
            "title_rect": title_rect,
            "title_font": title_font,
            "title_text": self._title or self._filename or self.locale().text("ai.artifact.untitled", "未命名产物"),
            "subtitle_rect": subtitle_rect,
            "subtitle_font": subtitle_font,
            "subtitle_text": subtitle_text,
            "preview_rect": preview_rect,
            "preview_lines": preview_lines,
            "preview_font": preview_font,
            "preview_line_h": preview_line_h,
            "preview_pad": preview_pad,
            "action_rects": action_rects,
            "action_font": action_font,
            "height": total_h,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 10.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("PrimaryLight5" if self._hover else "BorderLight"),
            border_width=float(self.token("ElArtifactCardBorderWidth")[0]),
            radius=float(self.token("ElArtifactCardRadius")),
        )
        info = self._layout(rect)
        self._action_rects = [(item["index"], item["rect"]) for item in info["action_rects"]]
        icon_rect = info["icon_rect"]
        paint_box(
            painter,
            icon_rect,
            bg=self.color("PrimaryLight9"),
            border=None,
            border_width=0.0,
            radius=float(self.token("ElCornerRadiusBase")),
        )
        icon_name = self._TYPE_ICONS.get(self._artifact_type, "document")
        icon_size = icon_rect.width() * 0.52
        ElIcons.paint(
            painter,
            QRectF(
                icon_rect.center().x() - icon_size / 2.0,
                icon_rect.center().y() - icon_size / 2.0,
                icon_size,
                icon_size,
            ),
            icon_name,
            self.color("Primary"),
        )
        badge_rect = info["badge_rect"]
        paint_box(
            painter,
            badge_rect,
            bg=self.color("PrimaryLight9"),
            border=None,
            border_width=0.0,
            radius=float(self.token("ElArtifactCardBadgeRadius")),
        )
        draw_text(
            painter,
            badge_rect,
            info["badge_text"],
            info["badge_font"],
            self.color("Primary"),
            align=Qt.AlignmentFlag.AlignCenter,
        )
        draw_text(
            painter,
            info["title_rect"],
            info["title_text"],
            info["title_font"],
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        if info["subtitle_text"]:
            draw_text(
                painter,
                info["subtitle_rect"],
                info["subtitle_text"],
                info["subtitle_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if info["preview_lines"]:
            preview_rect = info["preview_rect"]
            paint_box(
                painter,
                preview_rect,
                bg=self.color("FillLight"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElArtifactCardPreviewRadius")),
            )
            _draw_wrapped_lines(
                painter,
                info["preview_lines"],
                info["preview_font"],
                self.color("TextRegular"),
                preview_rect.left() + float(info["preview_pad"][0]),
                preview_rect.top() + float(info["preview_pad"][1]),
                max(0.0, preview_rect.width() - float(info["preview_pad"][0]) - float(info["preview_pad"][2])),
                info["preview_line_h"],
            )
        for item in info["action_rects"]:
            index = item["index"]
            action_rect = item["rect"]
            hovered = index == self._hover_action
            paint_box(
                painter,
                action_rect,
                bg=self.color("PrimaryLight9" if hovered else "BgBase"),
                border=self.color("Primary" if hovered else "BorderLight"),
                border_width=float(self.token("ElArtifactCardActionBorderWidth")[0]),
                radius=float(self.token("ElArtifactCardActionRadius")),
            )
            draw_text(
                painter,
                action_rect,
                item["label"],
                info["action_font"],
                self.color("Primary" if hovered else "TextRegular"),
                align=Qt.AlignmentFlag.AlignCenter,
            )

    # -- 交互 -------------------------------------------------------------
    def _action_at(self, pos: QPointF) -> int:
        if not self._action_rects and self._actions:
            info = self._layout(QRectF(self.rect()))
            self._action_rects = [(item["index"], item["rect"]) for item in info["action_rects"]]
        for index, rect in self._action_rects:
            if rect.contains(pos):
                return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._action_at(event.position())
        if index != self._hover_action:
            self._hover_action = index
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_action != -1:
            self._hover_action = -1
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._action_at(event.position())
            if 0 <= index < len(self._actions):
                self.action_clicked.emit(self._actions[index])
                event.accept()
                return
            if self.rect().contains(event.position().toPoint()):
                self.clicked.emit()
                event.accept()
                return
        super().mouseReleaseEvent(event)


# ── 8. 代理任务计划列表 ──────────────────────────────────────────────────────


class ElAgentPlan(ElWidget):
    """代理任务计划列表：带状态的步骤列表（支持子项与状态更新）。"""

    def __init__(self, plan=None, *, title: str = "", parent=None) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._title = str(title) if title else self.locale().text("ai.agentPlan.title", "执行计划")
        self._items: list[dict] = []
        if plan:
            self._items = self._normalize_plan(plan)
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)

    # -- 数据 -------------------------------------------------------------
    def _normalize_plan(self, plan) -> list[dict]:
        result: list[dict] = []
        for item in plan or []:
            result.append(self._normalize_item(item))
        return result

    def _normalize_item(self, item) -> dict:
        if isinstance(item, dict):
            data = item
        elif hasattr(item, "title") or hasattr(item, "name"):
            data = {
                "title": getattr(item, "title", None) or getattr(item, "name", ""),
                "description": getattr(item, "description", ""),
                "status": getattr(item, "status", "Pending"),
                "children": getattr(item, "children", None),
                "duration_ms": getattr(item, "duration_ms", None),
                "id": getattr(item, "id", None),
            }
        else:
            data = {"title": str(item)}
        children = [self._normalize_item(child) for child in (data.get("children") or [])]
        return {
            "title": str(data.get("title", data.get("name", "")) or ""),
            "description": str(data.get("description", "") or ""),
            "status": _normalize_plan_status(data.get("status")),
            "children": children,
            "duration_ms": data.get("duration_ms"),
            "id": data.get("id"),
        }

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def plan(self) -> list[dict]:
        return copy.deepcopy(self._items)

    @plan.setter
    def plan(self, values) -> None:
        self.set_plan(values)

    @property
    def items(self) -> list[dict]:
        return copy.deepcopy(self._items)

    def set_plan(self, plan) -> None:
        """替换任务计划并触发 ``changed``。"""
        self._items = self._normalize_plan(plan)
        self.updateGeometry()
        self._refresh()
        self.changed.emit()

    def update_status(self, index, status: str) -> bool:
        """更新指定步骤（支持 int 下标或 tuple/list 路径）的状态。"""
        path = (index,) if not isinstance(index, (tuple, list)) else tuple(index)
        if not path:
            return False
        node_list = self._items
        node = None
        for depth, part in enumerate(path):
            try:
                position = int(part)
            except (TypeError, ValueError):
                return False
            if position < 0 or position >= len(node_list):
                return False
            node = node_list[position]
            if depth < len(path) - 1:
                node_list = node["children"]
        if node is None:
            return False
        new_status = _normalize_plan_status(status)
        if node["status"] == new_status:
            return True
        node["status"] = new_status
        self.updateGeometry()
        self._refresh()
        self.changed.emit()
        return True

    def _status_counts(self, nodes: list[dict]) -> tuple[int, int]:
        total = 0
        done = 0
        for node in nodes:
            total += 1
            if node["status"] == "Done":
                done += 1
            child_total, child_done = self._status_counts(node["children"])
            total += child_total
            done += child_done
        return total, done

    # -- 布局 -------------------------------------------------------------
    def _flatten(self) -> list[tuple[int, dict]]:
        rows: list[tuple[int, dict]] = []

        def walk(nodes: list[dict], depth: int) -> None:
            for node in nodes:
                rows.append((depth, node))
                if node["children"]:
                    walk(node["children"], depth + 1)

        walk(self._items, 0)
        return rows

    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElAgentPlanBorderWidth")[0])
        pad = self.token("ElAgentPlanPadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        y = inner.top()
        title_font = self.make_font("ElAgentPlanTitleFontSize", int(self.token("ElAgentPlanTitleFontWeight")))
        title_metrics = QFontMetricsF(title_font)
        summary_font = self.make_font("ElAgentPlanSummaryFontSize", 400)
        summary_metrics = QFontMetricsF(summary_font)
        header_rect = QRectF()
        summary_text = ""
        if self._title:
            header_h = max(title_metrics.height(), summary_metrics.height())
            header_rect = QRectF(inner.left(), y, inner.width(), header_h)
            total, done = self._status_counts(self._items)
            summary_text = (
                f"{done}/{total} 完成" if _is_zh(self) else f"{done}/{total} done"
            )
            y += header_h + float(self.token("ElAgentPlanItemsMargin")[1])
        step_margin = float(self.token("ElAgentPlanStepMargin")[3])
        dot_size = float(self.token("ElAgentPlanStatusDotSize"))
        dot_margin = self.token("ElAgentPlanStatusDotMargin")
        indent = float(self.token("ElSpacingLg"))
        title_step_font = self.make_font(
            "ElAgentPlanStepTitleFontSize", int(self.token("ElAgentPlanStepTitleFontWeight"))
        )
        title_step_metrics = QFontMetricsF(title_step_font)
        status_font = self.make_font("ElAgentPlanStatusFontSize", 400)
        status_metrics = QFontMetricsF(status_font)
        detail_font = self.make_font("ElAgentPlanDetailFontSize", 400)
        detail_metrics = QFontMetricsF(detail_font)
        detail_margin = float(self.token("ElAgentPlanDetailMargin")[1])
        rows_layout: list[dict] = []
        for depth, node in self._flatten():
            row_x = inner.left() + depth * indent
            row_left = row_x
            dot_rect = QRectF(row_left, y + float(dot_margin[1]), dot_size, dot_size)
            title_x = row_left + dot_size + float(dot_margin[2])
            status_text = self._status_label(node["status"])
            status_color = self._status_color_name(node["status"])
            status_w = status_metrics.horizontalAdvance(status_text)
            right = inner.right()
            status_rect = QRectF(right - status_w, y, status_w + 2.0, title_step_metrics.height())
            title_y = y
            title_h = title_step_metrics.height()
            detail_lines: list[str] = []
            detail_h = 0.0
            detail_top = y + title_h + detail_margin
            if node["description"]:
                detail_w = max(1.0, right - title_x)
                detail_lines = _wrap_text(node["description"], detail_font, detail_w)
                detail_h = len(detail_lines) * detail_metrics.lineSpacing()
            row_h = max(float(dot_margin[1]) + dot_size, title_h + (detail_margin + detail_h if detail_lines else 0.0))
            rows_layout.append({
                "depth": depth,
                "node": node,
                "top": y,
                "height": row_h,
                "dot_rect": dot_rect,
                "title_rect": QRectF(title_x, title_y, max(0.0, status_rect.left() - title_x - float(self.token("ElAgentPlanStatusGap")[0])), title_h),
                "status_rect": status_rect,
                "status_text": status_text,
                "status_color": status_color,
                "detail_lines": detail_lines,
                "detail_rect": QRectF(title_x, detail_top, max(1.0, right - title_x), detail_h),
                "detail_line_h": detail_metrics.lineSpacing(),
            })
            y += row_h + step_margin
        if rows_layout:
            y -= step_margin
        total_h = y - rect.top() + float(pad[3]) + bw
        return {
            "inner": inner,
            "header_rect": header_rect,
            "title_font": title_font,
            "summary_font": summary_font,
            "summary_text": summary_text,
            "rows": rows_layout,
            "title_step_font": title_step_font,
            "status_font": status_font,
            "detail_font": detail_font,
            "height": max(total_h, float(pad[1]) + float(pad[3]) + bw * 2.0),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    @staticmethod
    def _status_color_name(status: str) -> str:
        return {
            "Pending": "Info",
            "Running": "Primary",
            "Done": "Success",
            "Error": "Danger",
            "Skipped": "TextSecondary",
        }.get(status, "Info")

    def _status_label(self, status: str) -> str:
        mapping = {
            "Pending": self.locale().text("ai.agentPlan.pending", "等待中"),
            "Running": self.locale().text("ai.agentPlan.running", "进行中"),
            "Done": self.locale().text("ai.agentPlan.done", "已完成"),
            "Error": self.locale().text("ai.agentPlan.error", "失败"),
            "Skipped": self.locale().text("ai.agentPlan.skipped", "已跳过"),
        }
        return mapping.get(status, status)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElAgentPlanBorderWidth")[0]),
            radius=float(self.token("ElAgentPlanRadius")),
        )
        info = self._layout(rect)
        if self._title:
            header = info["header_rect"]
            summary_w = QFontMetricsF(info["summary_font"]).horizontalAdvance(info["summary_text"])
            draw_text(
                painter,
                header,
                self._title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            if info["summary_text"]:
                draw_text(
                    painter,
                    QRectF(header.right() - summary_w, header.top(), summary_w + 2.0, header.height()),
                    info["summary_text"],
                    info["summary_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
        if not info["rows"]:
            draw_text(
                painter,
                info["inner"],
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElAgentPlanDetailFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        dot_border = float(self.token("ElAgentPlanStatusDotBorderWidth"))
        for row in info["rows"]:
            node = row["node"]
            status = node["status"]
            dot_rect = row["dot_rect"]
            center = dot_rect.center()
            status_color = self.color(row["status_color"])
            if status == "Pending":
                painter.setPen(QPen(to_qcolor(status_color), dot_border))
                painter.setBrush(Qt.BrushStyle.NoBrush)
                painter.drawEllipse(dot_rect)
            elif status == "Running":
                painter.setPen(QPen(to_qcolor(self.color("PrimaryLight5")), dot_border))
                painter.setBrush(to_qcolor(self.color("Primary")))
                painter.drawEllipse(dot_rect)
            elif status == "Done":
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(self.color("Success")))
                painter.drawEllipse(dot_rect)
                icon_size = dot_rect.width() * 0.85
                ElIcons.paint(
                    painter,
                    QRectF(center.x() - icon_size / 2.0, center.y() - icon_size / 2.0, icon_size, icon_size),
                    "check",
                    self.color("White"),
                )
            elif status == "Error":
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(self.color("Danger")))
                painter.drawEllipse(dot_rect)
                icon_size = dot_rect.width() * 0.85
                ElIcons.paint(
                    painter,
                    QRectF(center.x() - icon_size / 2.0, center.y() - icon_size / 2.0, icon_size, icon_size),
                    "close",
                    self.color("White"),
                )
            else:  # Skipped
                painter.setPen(QPen(to_qcolor(self.color("TextSecondary")), dot_border))
                painter.setBrush(Qt.BrushStyle.NoBrush)
                painter.drawEllipse(dot_rect)
                painter.setPen(QPen(to_qcolor(self.color("TextSecondary")), dot_border))
                painter.drawLine(
                    QPointF(dot_rect.left() + dot_rect.width() * 0.22, center.y()),
                    QPointF(dot_rect.right() - dot_rect.width() * 0.22, center.y()),
                )
            title_font = info["title_step_font"]
            if status == "Done":
                title_font = self.make_font("ElAgentPlanStepTitleFontSize", int(self.token("ElAgentPlanStepTitleFontWeight")), strike_out=True)
            title_color = self.color("TextSecondary" if status in ("Done", "Skipped") else "TextPrimary")
            draw_text(
                painter,
                row["title_rect"],
                node["title"],
                title_font,
                title_color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            draw_text(
                painter,
                row["status_rect"],
                row["status_text"],
                info["status_font"],
                status_color,
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
            if row["detail_lines"]:
                _draw_wrapped_lines(
                    painter,
                    row["detail_lines"],
                    info["detail_font"],
                    self.color("TextSecondary"),
                    row["detail_rect"].left(),
                    row["detail_rect"].top(),
                    row["detail_rect"].width(),
                    row["detail_line_h"],
                )


# ── 9. 上下文用量条 ──────────────────────────────────────────────────────────


class ElContextMeter(ElWidget):
    """上下文用量条：圆角进度条 + 已用 / 上限 / 百分比文本。"""

    def __init__(
        self,
        used: float = 0,
        limit: float = 100000,
        *,
        show_text: bool = True,
        warning_ratio: float = 0.8,
        danger_ratio: float = 0.95,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._used = self._coerce_number(used)
        self._limit = self._coerce_number(limit)
        self._show_text = bool(show_text)
        self._warning_ratio = float(warning_ratio)
        self._danger_ratio = float(danger_ratio)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setMinimumWidth(int(round(float(self.token("ElControlHeightSmall")) * 5.0)))

    @staticmethod
    def _coerce_number(value) -> float:
        try:
            return float(value)
        except (TypeError, ValueError):
            return 0.0

    # -- 属性 -------------------------------------------------------------
    @property
    def used(self) -> float:
        return self._used

    @used.setter
    def used(self, value) -> None:
        value = self._coerce_number(value)
        if value != self._used:
            self._used = value
            self._emit_changed()
            self.update()

    @property
    def limit(self) -> float:
        return self._limit

    @limit.setter
    def limit(self, value) -> None:
        value = self._coerce_number(value)
        if value != self._limit:
            self._limit = value
            self._emit_changed()
            self.update()

    @property
    def ratio(self) -> float:
        """已用比例（0~1 钳制；上限 <= 0 时视为 0）。"""
        if self._limit <= 0:
            return 0.0
        return max(0.0, min(1.0, self._used / self._limit))

    @ratio.setter
    def ratio(self, value: float) -> None:
        value = max(0.0, min(1.0, self._coerce_number(value)))
        new_used = value * self._limit
        if new_used != self._used:
            self._used = new_used
            self._emit_changed()
            self.update()

    @property
    def show_text(self) -> bool:
        return self._show_text

    @show_text.setter
    def show_text(self, flag: bool) -> None:
        self._show_text = bool(flag)
        self.updateGeometry()
        self._refresh()

    @property
    def warning_ratio(self) -> float:
        return self._warning_ratio

    @warning_ratio.setter
    def warning_ratio(self, value: float) -> None:
        self._warning_ratio = float(value)
        self.update()

    @property
    def danger_ratio(self) -> float:
        return self._danger_ratio

    @danger_ratio.setter
    def danger_ratio(self, value: float) -> None:
        self._danger_ratio = float(value)
        self.update()

    def _emit_changed(self) -> None:
        self.changed.emit(self.ratio)

    def _status_color_name(self) -> str:
        ratio = self.ratio
        if ratio >= self._danger_ratio:
            return "Danger"
        if ratio >= self._warning_ratio:
            return "Warning"
        return "Primary"

    def _bar_geometry(self) -> tuple[float, float]:
        if not self._show_text:
            return (0.0, float(self.token("ElContextMeterBarHeight")))
        value_font = self.make_font("ElContextMeterValueFontSize", 400)
        metrics = QFontMetricsF(value_font)
        gap = float(self.token("ElContextMeterBarMargin")[1])
        bar_h = float(self.token("ElContextMeterBarHeight"))
        return (metrics.height() + gap, bar_h)

    def _content_height(self) -> float:
        text_h, bar_h = self._bar_geometry()
        return text_h + bar_h

    # -- 布局与绘制 -------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightSmall")) * 10.0
        height = self._content_height()
        if height <= 1:
            height = float(self.token("ElControlHeightDefault"))
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        text_h, bar_h = self._bar_geometry()
        bar_y = rect.top()
        if self._show_text:
            value_font = self.make_font("ElContextMeterValueFontSize", 400)
            percent_font = self.make_font(
                "ElContextMeterPercentFontSize", int(self.token("ElContextMeterPercentFontWeight"))
            )
            percent_metrics = QFontMetricsF(percent_font)
            percent_text = f"({self.ratio * 100.0:.0f}%)"
            percent_w = percent_metrics.horizontalAdvance(percent_text)
            status_color = self.color(self._status_color_name())
            used_text = _format_number(self._used)
            limit_text = _format_number(self._limit)
            if _is_zh(self):
                label = f"已用 {used_text} / {limit_text}"
            else:
                label = f"Used {used_text} / {limit_text}"
            gap = float(self.token("ElContextMeterPercentGap")[0])
            draw_text(
                painter,
                QRectF(rect.left(), rect.top(), max(0.0, rect.width() - percent_w - gap), text_h),
                label,
                value_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            draw_text(
                painter,
                QRectF(rect.right() - percent_w, rect.top(), percent_w + 2.0, text_h),
                percent_text,
                percent_font,
                status_color,
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
            bar_y = rect.top() + text_h
        radius = float(self.token("ElContextMeterBarRadius"))
        bar_radius = min(radius, bar_h / 2.0)
        track_rect = QRectF(rect.left(), bar_y, rect.width(), bar_h)
        painter.setPen(Qt.PenStyle.NoPen)
        painter.setBrush(to_qcolor(self.color("FillDark")))
        painter.drawRoundedRect(track_rect, bar_radius, bar_radius)
        ratio = self.ratio
        if ratio > 0:
            fill_w = min(track_rect.width(), track_rect.width() * ratio)
            if fill_w > 0:
                fill_rect = QRectF(track_rect.left(), track_rect.top(), fill_w, bar_h)
                fill_radius = min(bar_radius, fill_w / 2.0, bar_h / 2.0)
                painter.setBrush(to_qcolor(self.color(self._status_color_name())))
                painter.drawRoundedRect(fill_rect, fill_radius, fill_radius)


# ── 10. 模型选择器 ───────────────────────────────────────────────────────────


class _ModelPickerPopup(ElOverlay):
    """ElModelPicker 的下拉面板（挂在 ElOverlay 上）。"""

    def __init__(self, owner: "ElModelPicker") -> None:
        super().__init__(
            placement=ElOverlayPlacement.BOTTOM_START,
            offset=float(ElTheme.token("ElModelPickerPopupOffset")),
            show_arrow=False,
        )
        self._owner = owner
        self._padding_token = "ElModelPickerPopupPadding"
        self._radius_token = "ElModelPickerRadius"
        self._scroll = 0.0
        self._hover_row = -1
        self._content_seen = QRectF()
        self.closed.connect(owner._on_popup_closed)

    def _desired_width(self) -> float | None:
        return float(self._owner.width())

    def _max_height(self) -> float:
        return float(ElTheme.token("ElModelPickerPopupMaxHeight"))

    def _content_max_height(self) -> float:
        pad = self._owner.token("ElModelPickerPopupPadding")
        return max(1.0, self._max_height() - float(pad[1]) - float(pad[3]))

    def _row_height(self, model: dict) -> float:
        owner = self._owner
        pad = owner.token("ElModelPickerItemPadding")
        name_font = owner.make_font("ElModelPickerItemNameFontSize", int(owner.token("ElModelPickerItemNameFontWeight")))
        name_h = QFontMetricsF(name_font).height()
        meta = self._meta_text(model)
        if not meta:
            return float(pad[1]) + float(pad[3]) + name_h
        meta_font = owner.make_font("ElModelPickerItemMetaFontSize", 400)
        meta_h = QFontMetricsF(meta_font).height()
        meta_margin = float(owner.token("ElModelPickerItemMetaMargin")[1])
        return float(pad[1]) + float(pad[3]) + name_h + meta_margin + meta_h

    @staticmethod
    def _meta_text(model: dict) -> str:
        parts = [part for part in (model.get("provider", ""), model.get("tag", ""), model.get("description", "")) if part]
        return " · ".join(str(part) for part in parts)

    def _layout_rows(self) -> list[dict]:
        rows: list[dict] = []
        y = 0.0
        margin = float(self._owner.token("ElModelPickerItemMargin")[3])
        for model in self._owner._models:
            height = self._row_height(model)
            rows.append({"model": model, "top": y, "height": height, "margin": margin})
            y += height + margin
        return rows

    def body_size_hint(self) -> QSize:
        models = self._owner._models
        if not models:
            font = self._owner.make_font("ElModelPickerItemNameFontSize", 400)
            return QSize(0, int(round(QFontMetricsF(font).height() * 2.0)))
        total = 0.0
        margin = float(self._owner.token("ElModelPickerItemMargin")[3])
        for model in models:
            total += self._row_height(model) + margin
        total = max(0.0, total - margin)
        height = min(total, self._content_max_height())
        return QSize(0, max(1, int(round(height))))

    def _row_at(self, pos: QPointF) -> int:
        if not self._content_seen.contains(pos):
            return -1
        local_y = pos.y() - self._content_seen.top() + self._scroll
        rows = self._layout_rows()
        for index, row in enumerate(rows):
            if row["top"] <= local_y < row["top"] + row["height"]:
                return index
        return -1

    def _clamp_scroll(self, rows: list[dict]) -> None:
        total = sum(row["height"] + row["margin"] for row in rows)
        if rows:
            total = max(0.0, total - rows[-1]["margin"])
        view_h = min(total, self._content_max_height())
        self._scroll = max(0.0, min(max(0.0, total - view_h), self._scroll))

    def _ensure_visible(self, index: int) -> None:
        rows = self._layout_rows()
        if index < 0 or index >= len(rows):
            return
        row = rows[index]
        view_h = min(sum(r["height"] + r["margin"] for r in rows), self._content_max_height())
        if row["top"] < self._scroll:
            self._scroll = row["top"]
        elif row["top"] + row["height"] > self._scroll + view_h:
            self._scroll = row["top"] + row["height"] - view_h
        self._clamp_scroll(rows)

    def _update_hover_to_selected(self) -> None:
        self._hover_row = -1
        self._scroll = 0.0
        for index, model in enumerate(self._owner._models):
            if model["id"] == self._owner.value:
                self._hover_row = index
                self._ensure_visible(index)
                return

    def paint_body(self, painter: QPainter, content: QRectF) -> None:
        self._content_seen = QRectF(content)
        owner = self._owner
        rows = self._layout_rows()
        if not rows:
            draw_text(
                painter,
                content,
                owner.empty_text,
                owner.make_font("ElModelPickerItemNameFontSize", 400),
                ElTheme.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        self._clamp_scroll(rows)
        view_h = min(sum(row["height"] + row["margin"] for row in rows), self._content_max_height())
        item_pad = owner.token("ElModelPickerItemPadding")
        radius = float(owner.token("ElModelPickerItemRadius"))
        name_weight = int(owner.token("ElModelPickerItemNameFontWeight"))
        name_font = owner.make_font("ElModelPickerItemNameFontSize", name_weight)
        meta_font = owner.make_font("ElModelPickerItemMetaFontSize", 400)
        meta_margin = float(owner.token("ElModelPickerItemMetaMargin")[1])
        check_size = float(owner.token("ElModelPickerCheckSize"))
        check_margin = float(owner.token("ElModelPickerCheckMargin")[0])
        painter.save()
        painter.setClipRect(content)
        for index, row in enumerate(rows):
            top = content.top() + row["top"] - self._scroll
            if top + row["height"] < content.top() or top > content.bottom():
                continue
            model = row["model"]
            selected = model["id"] == owner.value
            hovered = index == self._hover_row
            item_rect = QRectF(content.left(), top, content.width(), row["height"])
            if selected or hovered:
                paint_box(
                    painter,
                    item_rect,
                    bg=ElTheme.color("PrimaryLight9" if selected else "FillLight"),
                    border=None,
                    border_width=0.0,
                    radius=radius,
                )
            right = item_rect.right() - float(item_pad[2])
            if selected:
                check_rect = QRectF(
                    right - check_size,
                    item_rect.center().y() - check_size / 2.0,
                    check_size,
                    check_size,
                )
                ElIcons.paint(painter, check_rect, "check", ElTheme.color("Primary"))
                right = check_rect.left() - check_margin
            name_rect = QRectF(
                item_rect.left() + float(item_pad[0]),
                top + float(item_pad[1]),
                max(0.0, right - item_rect.left() - float(item_pad[0])),
                QFontMetricsF(name_font).height(),
            )
            draw_text(
                painter,
                name_rect,
                model["name"],
                name_font,
                ElTheme.color("Primary" if selected else "TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            meta = self._meta_text(model)
            if meta:
                meta_rect = QRectF(
                    name_rect.left(),
                    name_rect.bottom() + meta_margin,
                    name_rect.width(),
                    QFontMetricsF(meta_font).height(),
                )
                draw_text(
                    painter,
                    meta_rect,
                    meta,
                    meta_font,
                    ElTheme.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        painter.restore()
        total = sum(row["height"] + row["margin"] for row in rows)
        if rows:
            total = max(0.0, total - rows[-1]["margin"])
        if total > view_h + 0.5:
            bar_w = max(2.0, float(owner.token("ElSpacingXs")))
            thumb_h = max(float(owner.token("ElSpacingLg")), view_h * view_h / total)
            ratio = self._scroll / max(1.0, total - view_h)
            bar_x = content.right() - bar_w
            bar_y = content.top() + (view_h - thumb_h) * ratio
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(ElTheme.color("TextDisabled")))
            painter.drawRoundedRect(QRectF(bar_x, bar_y, bar_w, thumb_h), bar_w / 2.0, bar_w / 2.0)

    # -- 交互 -------------------------------------------------------------
    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        row = self._row_at(event.position())
        if row != self._hover_row:
            self._hover_row = row
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_row != -1:
            self._hover_row = -1
            self.update()
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        rows = self._layout_rows()
        if not rows:
            return
        step = float(self._owner.token("ElModelPickerItemPadding")[1]) * 2.0 + QFontMetricsF(
            self._owner.make_font("ElModelPickerItemNameFontSize", 400)
        ).height()
        self._scroll += -event.angleDelta().y() / 120.0 * step
        self._clamp_scroll(rows)
        self.update()
        event.accept()

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            row = self._row_at(event.position())
            if 0 <= row < len(self._owner._models):
                self._owner._select_model(self._owner._models[row])
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        key = event.key()
        if key == Qt.Key.Key_Down:
            self._move_hover(1)
            event.accept()
            return
        if key == Qt.Key.Key_Up:
            self._move_hover(-1)
            event.accept()
            return
        if key in (Qt.Key.Key_Return, Qt.Key.Key_Enter):
            if 0 <= self._hover_row < len(self._owner._models):
                self._owner._select_model(self._owner._models[self._hover_row])
            event.accept()
            return
        if key == Qt.Key.Key_Escape:
            self.close_overlay()
            event.accept()
            return
        super().keyPressEvent(event)

    def _move_hover(self, delta: int) -> None:
        models = self._owner._models
        if not models:
            return
        position = self._hover_row if 0 <= self._hover_row < len(models) else (-1 if delta > 0 else len(models))
        self._hover_row = (position + delta) % len(models)
        self._ensure_visible(self._hover_row)
        self.update()


class ElModelPicker(ElWidget):
    """模型选择器：字段外形 + ElOverlay 下拉模型列表。"""

    def __init__(self, models=None, value=None, *, placeholder: str = "", parent=None) -> None:
        super().__init__(parent)
        self.changed = ElSignal()
        self._models: list[dict] = []
        self._value = value
        self._placeholder = str(placeholder or "")
        self._popup: _ModelPickerPopup | None = None
        self._visible_flag = False
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self.setCursor(Qt.CursorShape.PointingHandCursor)
        self.setMouseTracking(True)
        if models:
            self.set_models(models)

    # -- 数据与属性 -------------------------------------------------------
    @staticmethod
    def _normalize_model(item) -> dict:
        if isinstance(item, dict):
            identifier = item.get("id", item.get("value", item.get("name", "")))
            name = item.get("name", item.get("label", identifier))
            return {
                "id": identifier,
                "name": str(name if name is not None else identifier),
                "provider": str(item.get("provider", "") or ""),
                "description": str(item.get("description", "") or ""),
                "tag": str(item.get("tag", "") or ""),
            }
        text = str(item)
        return {"id": text, "name": text, "provider": "", "description": "", "tag": ""}

    @property
    def models(self) -> list[dict]:
        return [dict(model) for model in self._models]

    @models.setter
    def models(self, values) -> None:
        self.set_models(values)

    def set_models(self, models) -> None:
        """设置可选模型列表并刷新下拉面板。"""
        self._models = [self._normalize_model(item) for item in (models or [])]
        if self._popup is not None and self._popup.is_open:
            self._popup._reposition()
            self._popup.update()
        self._refresh()

    @property
    def value(self):
        return self._value

    @value.setter
    def value(self, val) -> None:
        self.set_value(val, emit=False)

    def set_value(self, val, *, emit: bool = True) -> None:
        changed = val != self._value
        self._value = val
        if self._popup is not None and self._popup.is_open:
            self._popup._update_hover_to_selected()
            self._popup.update()
        self._refresh()
        if changed and emit:
            self.changed.emit(self._value)

    @property
    def current_model(self) -> dict | None:
        for model in self._models:
            if model["id"] == self._value:
                return dict(model)
        return None

    @property
    def placeholder(self) -> str:
        return self._placeholder or self.locale().text("el.select.placeholder", "请选择")

    @placeholder.setter
    def placeholder(self, value: str) -> None:
        self._placeholder = str(value or "")
        self._refresh()

    @property
    def empty_text(self) -> str:
        return self.locale().text("el.common.noData", "无数据")

    @property
    def display_text(self) -> str:
        model = self.current_model
        if model is None:
            return self.placeholder
        if model["provider"]:
            return f"{model['name']} · {model['provider']}"
        return model["name"]

    @property
    def is_dropdown_open(self) -> bool:
        return self._popup is not None and self._popup.is_open

    # -- 下拉面板 ---------------------------------------------------------
    def _ensure_popup(self) -> _ModelPickerPopup:
        if self._popup is None:
            self._popup = _ModelPickerPopup(self)
        return self._popup

    def open_dropdown(self) -> None:
        if not self.isEnabled() or self.is_dropdown_open:
            return
        popup = self._ensure_popup()
        popup._scroll = 0.0
        popup._hover_row = -1
        popup.show_at(self)
        self._visible_flag = True
        popup._update_hover_to_selected()
        popup.update()
        self.update()

    def close_dropdown(self) -> None:
        if self._popup is not None and self._popup.is_open:
            self._popup.close_overlay()
        else:
            self._on_popup_closed()

    def toggle_dropdown(self) -> None:
        if self.is_dropdown_open:
            self.close_dropdown()
        else:
            self.open_dropdown()

    def _on_popup_closed(self) -> None:
        self._visible_flag = False
        self.update()

    def _select_model(self, model: dict) -> None:
        identifier = model["id"]
        changed = identifier != self._value
        self._value = identifier
        if self._popup is not None and self._popup.is_open:
            self._popup.close_overlay()
        self._refresh()
        if changed:
            self.changed.emit(identifier)

    # -- 布局与绘制 -------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = float(self.token("ElControlHeightSmall")) * 12.0
        height = float(self.token("ElModelPickerMinHeight"))
        return QSize(max(1, int(round(width))), max(1, int(round(height))))

    def _border_color(self):
        if not self.isEnabled():
            return self.color("DisabledBorder")
        if self.is_dropdown_open or self.hasFocus():
            return self.color("Primary")
        if self._hover:
            return self.color("TextDisabled")
        return self.color("Border")

    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("DisabledBg" if not self.isEnabled() else "BgBase"),
            border=self._border_color(),
            border_width=float(self.token("ElModelPickerBorderWidth")[0]),
            radius=float(self.token("ElModelPickerRadius")),
        )
        pad = self.token("ElModelPickerPadding")
        caret_size = float(self.token("ElModelPickerCaretSize"))
        caret_margin = float(self.token("ElModelPickerCaretMargin")[0])
        center_y = rect.center().y()
        caret_rect = QRectF(rect.right() - float(pad[2]) - caret_size, center_y - caret_size / 2.0, caret_size, caret_size)
        painter.save()
        painter.translate(caret_rect.center())
        if self.is_dropdown_open:
            painter.rotate(180.0)
        local = QRectF(-caret_size / 2.0, -caret_size / 2.0, caret_size, caret_size)
        ElIcons.paint(painter, local, "arrow-down", self.color("TextPlaceholder" if self.isEnabled() else "TextDisabled"))
        painter.restore()
        inner_h = max(1.0, rect.height() - float(pad[1]) - float(pad[3]))
        icon_size = min(inner_h, float(self.token("ElControlHeightSmall")) * 0.75)
        model = self.current_model
        icon_rect = QRectF(rect.left() + float(pad[0]), center_y - icon_size / 2.0, icon_size, icon_size)
        ElIcons.paint(
            painter,
            icon_rect,
            "magic-stick" if model is not None else "cpu",
            self.color("Primary" if model is not None else "TextSecondary"),
        )
        gap = float(self.token("ElSpacingSm"))
        text_left = icon_rect.right() + gap
        text_right = caret_rect.left() - caret_margin
        text_w = max(0.0, text_right - text_left)
        if model is None:
            draw_text(
                painter,
                QRectF(text_left, rect.top(), text_w, rect.height()),
                self.placeholder,
                self.make_font("ElModelPickerTextFontSize", 400),
                self.color("TextPlaceholder"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        else:
            name_font = self.make_font("ElModelPickerTextFontSize", 500)
            name_metrics = QFontMetricsF(name_font)
            name_w = name_metrics.horizontalAdvance(model["name"])
            provider = model["provider"]
            if provider:
                detail_font = self.make_font("ElModelPickerDetailFontSize", 400)
                detail_metrics = QFontMetricsF(detail_font)
                provider_gap = float(self.token("ElSpacingXs"))
                provider_w = detail_metrics.horizontalAdvance(provider)
                available_name = max(0.0, text_w - (provider_w + provider_gap if provider_w + provider_gap < text_w else 0.0))
                draw_text(
                    painter,
                    QRectF(text_left, rect.top(), min(name_w, available_name), rect.height()),
                    model["name"],
                    name_font,
                    self.color("TextPrimary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                used_w = min(name_w, available_name)
                if used_w + provider_gap + provider_w <= text_w:
                    draw_text(
                        painter,
                        QRectF(text_left + used_w + provider_gap, rect.top(), provider_w + 2.0, rect.height()),
                        provider,
                        detail_font,
                        self.color("TextSecondary"),
                        align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    )
                elif used_w < text_w:
                    remaining = max(0.0, text_w - used_w - provider_gap)
                    if remaining > 1:
                        draw_text(
                            painter,
                            QRectF(text_left + used_w + provider_gap, rect.top(), remaining, rect.height()),
                            provider,
                            detail_font,
                            self.color("TextSecondary"),
                            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                            elide=True,
                        )
            else:
                draw_text(
                    painter,
                    QRectF(text_left, rect.top(), text_w, rect.height()),
                    model["name"],
                    name_font,
                    self.color("TextPrimary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )

    # -- 交互 -------------------------------------------------------------
    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton and self.isEnabled():
            self.toggle_dropdown()
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def keyPressEvent(self, event) -> None:  # noqa: N802
        if event.key() in (Qt.Key.Key_Space, Qt.Key.Key_Return, Qt.Key.Key_Enter, Qt.Key.Key_Down):
            if not self.is_dropdown_open:
                self.open_dropdown()
            elif self._popup is not None:
                self._popup._move_hover(1)
            event.accept()
            return
        if event.key() == Qt.Key.Key_Escape:
            self.close_dropdown()
            event.accept()
            return
        super().keyPressEvent(event)

    def _on_theme_changed(self) -> None:
        if self._popup is not None and self._popup.is_open:
            self._popup.update()
        super()._on_theme_changed()


# ── 11. 建议芯片组 ───────────────────────────────────────────────────────────


class ElSuggestionChips(ElWidget):
    """建议芯片组：圆角胶囊按钮，自换行布局，点击发出 ``selected(value)``。"""

    def __init__(self, suggestions=None, *, wrap: bool = True, title: str = "", parent=None) -> None:
        super().__init__(parent)
        self.selected = ElSignal()
        self._suggestions: list[dict] = []
        self._wrap = bool(wrap)
        self._title = str(title or "")
        self._hover_index = -1
        self._active_index = -1
        self._item_rects: list[tuple[int, QRectF]] = []
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        if suggestions:
            self.set_suggestions(suggestions)

    # -- 数据 -------------------------------------------------------------
    @staticmethod
    def _normalize_suggestion(item) -> dict:
        if isinstance(item, dict):
            label = str(item.get("label", item.get("value", "")) or "")
            value = item.get("value", label)
        elif isinstance(item, (tuple, list)) and item:
            label = str(item[0])
            value = item[1] if len(item) > 1 else label
        else:
            label = str(item)
            value = item
        return {"label": label, "value": value}

    @property
    def suggestions(self) -> list[dict]:
        return [dict(item) for item in self._suggestions]

    @suggestions.setter
    def suggestions(self, values) -> None:
        self.set_suggestions(values)

    def set_suggestions(self, suggestions) -> None:
        """替换建议列表。"""
        self._suggestions = [self._normalize_suggestion(item) for item in (suggestions or [])]
        self._hover_index = -1
        self._active_index = -1
        self._item_rects = []
        self.updateGeometry()
        self._refresh()

    def add_suggestion(self, label: str, value=None) -> dict:
        item = self._normalize_suggestion({"label": label, "value": label if value is None else value})
        self._suggestions.append(item)
        self._item_rects = []
        self.updateGeometry()
        self._refresh()
        return dict(item)

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def wrap(self) -> bool:
        return self._wrap

    @wrap.setter
    def wrap(self, flag: bool) -> None:
        self._wrap = bool(flag)
        self.updateGeometry()
        self._refresh()

    def clear(self) -> None:
        self._suggestions = []
        self._hover_index = -1
        self._active_index = -1
        self._item_rects = []
        self.updateGeometry()
        self._refresh()

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        pad = self.token("ElSuggestionChipsPadding")
        inner_left = rect.left() + float(pad[0])
        inner_right = rect.right() - float(pad[2])
        y = rect.top() + float(pad[1])
        header_font = self.make_font(
            "ElSuggestionChipsHeaderFontSize", int(self.token("ElSuggestionChipsHeaderFontWeight"))
        )
        header_metrics = QFontMetricsF(header_font)
        header_rect = QRectF()
        if self._title:
            header_h = header_metrics.height()
            header_rect = QRectF(inner_left, y, max(1.0, inner_right - inner_left), header_h)
            y += header_h + float(self.token("ElSuggestionChipsHeaderMargin")[3])
        chip_font = self.make_font("ElSuggestionChipsChipFontSize", 400)
        chip_metrics = QFontMetricsF(chip_font)
        chip_h = float(self.token("ElSuggestionChipsChipHeight"))
        chip_pad = self.token("ElSuggestionChipsChipPadding")
        item_margin = self.token("ElSuggestionChipsItemMargin")
        margin_right = float(item_margin[2])
        margin_bottom = float(item_margin[3])
        x = inner_left
        row_top = y
        row_h = 0.0
        rows: list[dict] = []
        for index, suggestion in enumerate(self._suggestions):
            width = float(chip_pad[0]) + float(chip_pad[2]) + chip_metrics.horizontalAdvance(suggestion["label"])
            if self._wrap and x > inner_left and x + width > inner_right + 0.5:
                row_top = row_top + row_h + margin_bottom
                row_h = 0.0
                x = inner_left
            rect_chip = QRectF(x, row_top, width, chip_h)
            rows.append({"index": index, "rect": rect_chip, "suggestion": suggestion})
            x += width + margin_right
            row_h = max(row_h, chip_h)
        total_h = (row_top + row_h - rect.top()) if rows else 0.0
        if rows:
            total_h += float(pad[3]) + margin_bottom
        else:
            total_h = float(pad[1]) + float(pad[3])
        total_h = max(total_h, float(pad[1]) + float(pad[3]))
        return {
            "height": total_h,
            "header_rect": header_rect,
            "header_font": header_font,
            "rows": rows,
            "chip_font": chip_font,
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        if self._wrap:
            width = _preferred_width(self, 15.0)
            info = self._layout(QRectF(0.0, 0.0, width, 0.0))
            return QSize(int(round(width)), max(1, int(round(info["height"]))))
        info = self._layout(QRectF(0.0, 0.0, 100000.0, 0.0))
        width = 0.0
        for row in info["rows"]:
            width = max(width, row["rect"].right())
        pad = self.token("ElSuggestionChipsPadding")
        width = max(width + float(pad[2]), float(self.token("ElControlHeightDefault")) * 2.0)
        return QSize(max(1, int(round(width))), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        info = self._layout(rect)
        self._item_rects = [(row["index"], row["rect"]) for row in info["rows"]]
        if self._title:
            draw_text(
                painter,
                info["header_rect"],
                self._title,
                info["header_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        border_w = float(self.token("ElSuggestionChipsChipBorderWidth")[0])
        radius = float(self.token("ElSuggestionChipsChipRadius"))
        for row in info["rows"]:
            index = row["index"]
            hovered = index == self._hover_index
            active = index == self._active_index
            if active or hovered:
                bg = self.color("PrimaryLight9")
                border = self.color("Primary")
                fg = self.color("Primary")
            else:
                bg = self.color("BgBase")
                border = self.color("Border")
                fg = self.color("TextRegular")
            paint_box(painter, row["rect"], bg=bg, border=border, border_width=border_w, radius=radius)
            draw_text(
                painter,
                row["rect"],
                row["suggestion"]["label"],
                info["chip_font"],
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
                elide=True,
            )

    # -- 交互 -------------------------------------------------------------
    def _index_at(self, pos: QPointF) -> int:
        if not self._item_rects and self._suggestions:
            info = self._layout(QRectF(self.rect()))
            self._item_rects = [(row["index"], row["rect"]) for row in info["rows"]]
        for index, rect in self._item_rects:
            if rect.contains(pos):
                return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.setCursor(Qt.CursorShape.PointingHandCursor if index >= 0 else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._index_at(event.position())
            if 0 <= index < len(self._suggestions):
                self._active_index = index
                self.update()
                self.selected.emit(self._suggestions[index]["value"])
                event.accept()
                return
        super().mouseReleaseEvent(event)


# ── 12. 划词内联 AI 工具条 ───────────────────────────────────────────────────


_DEFAULT_INLINE_AI_ACTIONS = (
    {"name": "explain", "label": "解释", "icon": "chat-line-round"},
    {"name": "translate", "label": "翻译", "icon": "compass"},
    {"name": "summarize", "label": "总结", "icon": "document"},
    {"name": "polish", "label": "润色", "icon": "magic-stick"},
    {"name": "rewrite", "label": "重写", "icon": "refresh"},
)


class ElInlineAiToolbar(ElWidget):
    """划词内联 AI 工具条：圆角浮条 + 可配动作按钮。"""

    def __init__(self, actions=None, parent=None) -> None:
        super().__init__(parent)
        self.action = ElSignal()
        self._actions: list[dict] = []
        self._hover_index = -1
        self._action_rects: list[tuple[int, QRectF]] = []
        self.setSizePolicy(QSizePolicy.Policy.Fixed, QSizePolicy.Policy.Fixed)
        self.setMouseTracking(True)
        if actions is None:
            actions = list(_DEFAULT_INLINE_AI_ACTIONS)
        self.set_actions(actions)

    # -- 数据 -------------------------------------------------------------
    @staticmethod
    def _normalize_action(item) -> dict:
        if isinstance(item, dict):
            name = str(item.get("name", item.get("label", "")) or "")
            label = str(item.get("label", name) or name)
            icon = item.get("icon")
            if icon is not None:
                try:
                    icon = ElIcons.get(icon)
                except (KeyError, AttributeError):
                    icon = None
        else:
            name = str(item)
            label = name
            icon = None
        return {"name": name, "label": label, "icon": icon}

    @property
    def actions(self) -> list[dict]:
        return [dict(action) for action in self._actions]

    @actions.setter
    def actions(self, values) -> None:
        self.set_actions(values)

    def set_actions(self, actions) -> None:
        """替换动作列表（字符串或 ``{"name","label","icon"}``）。"""
        self._actions = [self._normalize_action(item) for item in (actions or [])]
        self._hover_index = -1
        self._action_rects = []
        self.updateGeometry()
        self._refresh()

    def _font(self):
        return self.make_font("ElInlineAiToolbarActionFontSize", 400)

    def _action_specs(self) -> list[dict]:
        pad = self.token("ElInlineAiToolbarActionPadding")
        font = self._font()
        metrics = QFontMetricsF(font)
        icon_size = float(self.token("ElInlineAiToolbarActionFontSize"))
        gap = float(self.token("ElInlineAiToolbarBadgeMargin")[2])
        height = float(self.token("ElInlineAiToolbarActionHeight"))
        specs: list[dict] = []
        for action in self._actions:
            width = float(pad[0]) + float(pad[2]) + metrics.horizontalAdvance(action["label"])
            if action["icon"]:
                width += icon_size + gap
            specs.append({"action": action, "width": width, "height": height, "icon_size": icon_size, "gap": gap, "font": font})
        return specs

    def _build_rects(self, left: float, top: float) -> list[tuple[int, dict, QRectF]]:
        specs = self._action_specs()
        spacing = float(self.token("ElInlineAiToolbarBadgeMargin")[2])
        result: list[tuple[int, dict, QRectF]] = []
        x = left
        for index, spec in enumerate(specs):
            rect = QRectF(x, top, spec["width"], spec["height"])
            result.append((index, spec, rect))
            x += spec["width"] + spacing
        return result

    def _total_width(self) -> float:
        pad = self.token("ElInlineAiToolbarPadding")
        specs = self._action_specs()
        spacing = float(self.token("ElInlineAiToolbarBadgeMargin")[2])
        content = sum(spec["width"] for spec in specs) + spacing * max(0, len(specs) - 1)
        return float(pad[0]) + float(pad[2]) + content

    def _bar_height(self) -> float:
        pad = self.token("ElInlineAiToolbarPadding")
        return float(pad[1]) + float(pad[3]) + float(self.token("ElInlineAiToolbarActionHeight"))

    def sizeHint(self) -> QSize:  # noqa: N802
        return QSize(max(1, int(round(self._total_width()))), max(1, int(round(self._bar_height()))))

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgOverlay"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElInlineAiToolbarBorderWidth")[0]),
            radius=float(self.token("ElInlineAiToolbarRadius")),
        )
        pad = self.token("ElInlineAiToolbarPadding")
        left = rect.left() + float(pad[0])
        top = rect.top() + float(pad[1])
        entries = self._build_rects(left, top)
        self._action_rects = [(index, item_rect) for index, _spec, item_rect in entries]
        action_pad = self.token("ElInlineAiToolbarActionPadding")
        action_radius = float(self.token("ElInlineAiToolbarActionRadius"))
        for index, spec, item_rect in entries:
            hovered = index == self._hover_index
            if hovered:
                paint_box(
                    painter,
                    item_rect,
                    bg=self.color("PrimaryLight9"),
                    border=None,
                    border_width=0.0,
                    radius=action_radius,
                )
            color = self.color("Primary" if hovered else "TextRegular")
            x = item_rect.left() + float(action_pad[0])
            action = spec["action"]
            if action["icon"]:
                icon_size = spec["icon_size"]
                ElIcons.paint(
                    painter,
                    QRectF(x, item_rect.center().y() - icon_size / 2.0, icon_size, icon_size),
                    action["icon"],
                    color,
                )
                x += icon_size + spec["gap"]
            draw_text(
                painter,
                QRectF(x, item_rect.top(), max(0.0, item_rect.right() - float(action_pad[2]) - x), item_rect.height()),
                action["label"],
                spec["font"],
                color,
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    # -- 交互 -------------------------------------------------------------
    def _index_at(self, pos: QPointF) -> int:
        if not self._action_rects and self._actions:
            pad = self.token("ElInlineAiToolbarPadding")
            entries = self._build_rects(
                float(self.rect().left()) + float(pad[0]),
                float(self.rect().top()) + float(pad[1]),
            )
            self._action_rects = [(index, item_rect) for index, _spec, item_rect in entries]
        for index, rect in self._action_rects:
            if rect.contains(pos):
                return index
        return -1

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        index = self._index_at(event.position())
        if index != self._hover_index:
            self._hover_index = index
            self.setCursor(Qt.CursorShape.PointingHandCursor if index >= 0 else Qt.CursorShape.ArrowCursor)
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_index != -1:
            self._hover_index = -1
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            index = self._index_at(event.position())
            if 0 <= index < len(self._actions):
                self.action.emit(self._actions[index]["name"])
                event.accept()
                return
        super().mouseReleaseEvent(event)


# ── 13. 审批卡片 ─────────────────────────────────────────────────────────────


class ElApprovalCard(ElWidget):
    """审批卡片：标题、状态徽标、申请信息、明细与批准 / 拒绝操作。"""

    def __init__(
        self,
        title: str = "",
        *,
        description: str = "",
        requester: str = "",
        amount=None,
        status: str = "Pending",
        details=None,
        approve_text: str = "批准",
        reject_text: str = "拒绝",
        readonly: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self.approved = ElSignal()
        self.rejected = ElSignal()
        self.decided = ElSignal()
        self.changed = ElSignal()
        self._title = str(title or "")
        self._description = str(description or "")
        self._requester = str(requester or "")
        self._amount = amount
        self._status = _normalize_approval_status(status)
        self._details: list[tuple[str, str]] = self._normalize_details(details)
        self._approve_text = str(approve_text or "批准")
        self._reject_text = str(reject_text or "拒绝")
        self._readonly = bool(readonly)
        self._hover_button: str | None = None
        self._approve_rect = QRectF()
        self._reject_rect = QRectF()
        self._layout_cache: dict | None = None
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)

    # -- 数据与属性 -------------------------------------------------------
    @staticmethod
    def _normalize_details(items) -> list[tuple[str, str]]:
        if not items:
            return []
        if isinstance(items, dict):
            return [(str(key), str(value)) for key, value in items.items()]
        result: list[tuple[str, str]] = []
        for item in items:
            if isinstance(item, dict):
                if "label" in item or "value" in item:
                    result.append((str(item.get("label", "")), str(item.get("value", ""))))
                else:
                    for key, value in item.items():
                        result.append((str(key), str(value)))
            elif isinstance(item, (tuple, list)) and len(item) >= 2:
                result.append((str(item[0]), str(item[1])))
        return result

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def description(self) -> str:
        return self._description

    @description.setter
    def description(self, value: str) -> None:
        self._description = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def requester(self) -> str:
        return self._requester

    @requester.setter
    def requester(self, value: str) -> None:
        self._requester = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def amount(self):
        return self._amount

    @amount.setter
    def amount(self, value) -> None:
        self._amount = value
        self.updateGeometry()
        self._refresh()

    @property
    def status(self) -> str:
        return self._status

    @status.setter
    def status(self, value: str) -> None:
        normalized = _normalize_approval_status(value)
        if normalized == self._status:
            return
        self._status = normalized
        self.updateGeometry()
        self._refresh()

    @property
    def details(self) -> list[tuple[str, str]]:
        return list(self._details)

    @details.setter
    def details(self, items) -> None:
        self.set_details(items)

    def set_details(self, items) -> None:
        """设置详情键值列表（dict 或 ``[(label, value), ...]``）。"""
        self._details = self._normalize_details(items)
        self.updateGeometry()
        self._refresh()

    @property
    def approve_text(self) -> str:
        return self._approve_text

    @approve_text.setter
    def approve_text(self, value: str) -> None:
        self._approve_text = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def reject_text(self) -> str:
        return self._reject_text

    @reject_text.setter
    def reject_text(self, value: str) -> None:
        self._reject_text = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def readonly(self) -> bool:
        return self._readonly

    @readonly.setter
    def readonly(self, flag: bool) -> None:
        self._readonly = bool(flag)
        self.updateGeometry()
        self._refresh()

    def _status_label(self, status: str | None = None) -> str:
        target = status or self._status
        zh = _is_zh(self)
        mapping = {
            "Pending": "待审批" if zh else "Pending",
            "Approved": "已批准" if zh else "Approved",
            "Rejected": "已拒绝" if zh else "Rejected",
        }
        return mapping.get(target, target)

    @staticmethod
    def _status_color_name(status: str) -> str:
        return {"Pending": "Warning", "Approved": "Success", "Rejected": "Danger"}.get(status, "Warning")

    def _amount_text(self) -> str:
        if self._amount is None:
            return ""
        if isinstance(self._amount, dict):
            return ", ".join(f"{key}: {value}" for key, value in self._amount.items())
        if isinstance(self._amount, (int, float)) and not isinstance(self._amount, bool):
            return _format_number(self._amount)
        return str(self._amount)

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElApprovalCardBorderWidth")[0])
        pad = self.token("ElApprovalCardPadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        y = inner.top()
        title_font = self.make_font(
            "ElApprovalCardTitleFontSize", int(self.token("ElApprovalCardTitleFontWeight"))
        )
        title_metrics = QFontMetricsF(title_font)
        badge_font = self.make_font(
            "ElApprovalCardBadgeFontSize", int(self.token("ElApprovalCardBadgeFontWeight"))
        )
        badge_metrics = QFontMetricsF(badge_font)
        badge_pad = self.token("ElApprovalCardBadgePadding")
        badge_text = self._status_label()
        badge_w = float(badge_pad[0]) + float(badge_pad[2]) + badge_metrics.horizontalAdvance(badge_text)
        badge_h = float(self.token("ElApprovalCardBadgeHeight"))
        badge_rect = QRectF(inner.right() - badge_w, y, badge_w, badge_h)
        title_rect = QRectF(
            inner.left(),
            y,
            max(0.0, inner.width() - badge_w - float(self.token("ElSpacingSm"))),
            max(title_metrics.height(), badge_h),
        )
        y += max(title_metrics.height(), badge_h)
        # 申请人 / 金额
        meta_parts: list[str] = []
        if self._requester:
            meta_parts.append(
                f"申请人：{self._requester}" if _is_zh(self) else f"Requester: {self._requester}"
            )
        amount_text = self._amount_text()
        if amount_text:
            meta_parts.append(f"金额：{amount_text}" if _is_zh(self) else f"Amount: {amount_text}")
        meta_text = " · ".join(meta_parts)
        tool_font = self.make_font("ElApprovalCardToolFontSize", 400)
        tool_metrics = QFontMetricsF(tool_font)
        meta_rect = QRectF()
        if meta_text:
            y += float(self.token("ElApprovalCardToolMargin")[1])
            meta_rect = QRectF(inner.left(), y, inner.width(), tool_metrics.height())
            y += tool_metrics.height()
        # 描述
        description_font = self.make_font("ElApprovalCardDescriptionFontSize", 400)
        description_metrics = QFontMetricsF(description_font)
        description_lines: list[str] = []
        description_rect = QRectF()
        if self._description:
            y += float(self.token("ElApprovalCardDescriptionMargin")[1])
            description_lines = _wrap_text(self._description, description_font, inner.width())
            description_h = len(description_lines) * description_metrics.lineSpacing()
            description_rect = QRectF(inner.left(), y, inner.width(), description_h)
            y += description_h
        # 明细
        details_rect = QRectF()
        detail_rows: list[dict] = []
        if self._details:
            y += float(self.token("ElApprovalCardArgumentsMargin")[1])
            args_pad = self.token("ElApprovalCardArgumentsPadding")
            args_font = self.make_font("ElApprovalCardArgumentsFontSize", 400)
            args_metrics = QFontMetricsF(args_font)
            label_w = max(
                (args_metrics.horizontalAdvance(label) for label, _value in self._details), default=0.0
            )
            label_w = min(label_w, max(0.0, inner.width() * 0.4))
            row_h = args_metrics.lineSpacing()
            box_h = float(args_pad[1]) + float(args_pad[3]) + row_h * len(self._details)
            details_rect = QRectF(inner.left(), y, inner.width(), box_h)
            for row_index, (label, value) in enumerate(self._details):
                row_top = details_rect.top() + float(args_pad[1]) + row_index * row_h
                detail_rows.append({
                    "label": label,
                    "value": value,
                    "label_rect": QRectF(
                        details_rect.left() + float(args_pad[0]), row_top, label_w, row_h
                    ),
                    "value_rect": QRectF(
                        details_rect.left() + float(args_pad[0]) + label_w + float(self.token("ElSpacingMd")),
                        row_top,
                        max(0.0, inner.width() - float(args_pad[0]) - float(args_pad[2]) - label_w - float(self.token("ElSpacingMd"))),
                        row_h,
                    ),
                    "font": args_font,
                })
            y = details_rect.bottom()
        # 操作区 / 结果区
        buttons: list[dict] = []
        result_rect = QRectF()
        result_text = ""
        if self._status == "Pending" and not self._readonly:
            button_y = y + float(self.token("ElApprovalCardActionsMargin")[1])
            button_font = self.make_font("ElApprovalCardButtonFontSize", 400)
            button_metrics = QFontMetricsF(button_font)
            button_h = float(self.token("ElApprovalCardButtonHeight"))
            if rect.height() > 0:
                button_y = max(button_y, inner.bottom() - button_h)
            button_pad = self.token("ElApprovalCardButtonPadding")
            gap = float(self.token("ElApprovalCardButtonGap")[0])
            approve_w = float(button_pad[0]) + float(button_pad[2]) + button_metrics.horizontalAdvance(self._approve_text)
            reject_w = float(button_pad[0]) + float(button_pad[2]) + button_metrics.horizontalAdvance(self._reject_text)
            approve_x = inner.right() - approve_w
            reject_x = approve_x - gap - reject_w
            buttons.append({
                "key": "reject",
                "text": self._reject_text,
                "rect": QRectF(reject_x, button_y, reject_w, button_h),
                "font": button_font,
            })
            buttons.append({
                "key": "approve",
                "text": self._approve_text,
                "rect": QRectF(approve_x, button_y, approve_w, button_h),
                "font": button_font,
            })
            y = button_y + button_h
        elif self._status != "Pending":
            result_y = y + float(self.token("ElApprovalCardResultMargin")[1])
            result_pad = self.token("ElApprovalCardResultPadding")
            result_font = self.make_font("ElApprovalCardResultFontSize", 400)
            result_metrics = QFontMetricsF(result_font)
            result_text = (
                f"审批结果：{self._status_label()}"
                if _is_zh(self)
                else f"Result: {self._status_label()}"
            )
            result_h = float(result_pad[1]) + float(result_pad[3]) + result_metrics.height()
            if rect.height() > 0:
                result_y = max(result_y, inner.bottom() - result_h)
            result_rect = QRectF(inner.left(), result_y, inner.width(), result_h)
            y = result_y + result_h
        total_h = y - rect.top() + float(pad[3]) + bw
        return {
            "inner": inner,
            "title_rect": title_rect,
            "title_font": title_font,
            "badge_rect": badge_rect,
            "badge_text": badge_text,
            "badge_font": badge_font,
            "badge_pad": badge_pad,
            "meta_rect": meta_rect,
            "meta_text": meta_text,
            "tool_font": tool_font,
            "description_rect": description_rect,
            "description_lines": description_lines,
            "description_font": description_font,
            "description_line_h": description_metrics.lineSpacing(),
            "details_rect": details_rect,
            "detail_rows": detail_rows,
            "args_pad": self.token("ElApprovalCardArgumentsPadding"),
            "buttons": buttons,
            "result_rect": result_rect,
            "result_text": result_text,
            "result_font": self.make_font("ElApprovalCardResultFontSize", 400),
            "result_pad": self.token("ElApprovalCardResultPadding"),
            "height": max(total_h, float(pad[1]) + float(pad[3]) + bw * 2.0),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElApprovalCardBorderWidth")[0]),
            radius=float(self.token("ElApprovalCardRadius")),
        )
        info = self._layout(rect)
        self._layout_cache = info
        self._approve_rect = QRectF()
        self._reject_rect = QRectF()
        draw_text(
            painter,
            info["title_rect"],
            self._title or self.locale().text("ai.approval.title", "审批"),
            info["title_font"],
            self.color("TextPrimary"),
            align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )
        badge_color_name = self._status_color_name(self._status)
        badge_rect = info["badge_rect"]
        paint_box(
            painter,
            badge_rect,
            bg=self.color(f"{badge_color_name}Light9"),
            border=self.color(f"{badge_color_name}Light8"),
            border_width=0.0,
            radius=float(self.token("ElApprovalCardBadgeRadius")),
        )
        draw_text(
            painter,
            badge_rect,
            info["badge_text"],
            info["badge_font"],
            self.color(badge_color_name),
            align=Qt.AlignmentFlag.AlignCenter,
        )
        if info["meta_text"]:
            draw_text(
                painter,
                info["meta_rect"],
                info["meta_text"],
                info["tool_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if info["description_lines"]:
            _draw_wrapped_lines(
                painter,
                info["description_lines"],
                info["description_font"],
                self.color("TextRegular"),
                info["description_rect"].left(),
                info["description_rect"].top(),
                info["description_rect"].width(),
                info["description_line_h"],
            )
        if info["detail_rows"]:
            details_rect = info["details_rect"]
            paint_box(
                painter,
                details_rect,
                bg=self.color("FillLight"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElApprovalCardArgumentsRadius")),
            )
            for row in info["detail_rows"]:
                draw_text(
                    painter,
                    row["label_rect"],
                    row["label"],
                    row["font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
                draw_text(
                    painter,
                    row["value_rect"],
                    row["value"],
                    row["font"],
                    self.color("TextRegular"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )
        for button in info["buttons"]:
            key = button["key"]
            button_rect = button["rect"]
            hovered = self._hover_button == key
            if key == "approve":
                self._approve_rect = QRectF(button_rect)
                bg = self.color("PrimaryLight3" if hovered else "Primary")
                border = self.color("PrimaryLight3" if hovered else "Primary")
                fg = self.color("White")
            else:
                self._reject_rect = QRectF(button_rect)
                bg = self.color("DangerLight9" if hovered else "BgBase")
                border = self.color("Danger")
                fg = self.color("Danger")
            paint_box(
                painter,
                button_rect,
                bg=bg,
                border=border,
                border_width=float(self.token("ElApprovalCardButtonBorderWidth")[0]),
                radius=float(self.token("ElApprovalCardButtonRadius")),
            )
            draw_text(
                painter,
                button_rect,
                button["text"],
                button["font"],
                fg,
                align=Qt.AlignmentFlag.AlignCenter,
            )
        if info["result_text"]:
            result_rect = info["result_rect"]
            color_name = self._status_color_name(self._status)
            paint_box(
                painter,
                result_rect,
                bg=self.color(f"{color_name}Light9"),
                border=None,
                border_width=0.0,
                radius=float(self.token("ElApprovalCardResultRadius")),
            )
            result_pad = info["result_pad"]
            draw_text(
                painter,
                QRectF(
                    result_rect.left() + float(result_pad[0]),
                    result_rect.top() + float(result_pad[1]),
                    max(0.0, result_rect.width() - float(result_pad[0]) - float(result_pad[2])),
                    max(0.0, result_rect.height() - float(result_pad[1]) - float(result_pad[3])),
                ),
                info["result_text"],
                info["result_font"],
                self.color(color_name),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )

    # -- 交互 -------------------------------------------------------------
    def _button_at(self, pos: QPointF) -> str | None:
        if self._status != "Pending" or self._readonly:
            return None
        if self._approve_rect.isNull() and self._reject_rect.isNull():
            info = self._layout(QRectF(self.rect()))
            self._layout_cache = info
            for button in info["buttons"]:
                if button["key"] == "approve":
                    self._approve_rect = QRectF(button["rect"])
                elif button["key"] == "reject":
                    self._reject_rect = QRectF(button["rect"])
        if self._approve_rect.contains(pos):
            return "approve"
        if self._reject_rect.contains(pos):
            return "reject"
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        hit = self._button_at(event.position())
        if hit != self._hover_button:
            self._hover_button = hit
            self.setCursor(Qt.CursorShape.PointingHandCursor if hit else Qt.CursorShape.ArrowCursor)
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
            if hit == "approve":
                self._decide("Approved")
                event.accept()
                return
            if hit == "reject":
                self._decide("Rejected")
                event.accept()
                return
        super().mouseReleaseEvent(event)

    def approve(self) -> None:
        """以编程方式批准当前审批（仅 Pending 且非只读时生效）。"""
        self._decide("Approved")

    def reject(self) -> None:
        """以编程方式拒绝当前审批（仅 Pending 且非只读时生效）。"""
        self._decide("Rejected")

    def _decide(self, status: str) -> None:
        if self._status != "Pending" or self._readonly:
            return
        self._status = _normalize_approval_status(status)
        self._hover_button = None
        self.setCursor(Qt.CursorShape.ArrowCursor)
        self.updateGeometry()
        self._refresh()
        if self._status == "Approved":
            self.approved.emit()
        elif self._status == "Rejected":
            self.rejected.emit()
        self.decided.emit(self._status)
        self.changed.emit()


# ── 14. 终端输出视图 ─────────────────────────────────────────────────────────


class ElTerminalView(ElWidget):
    """终端输出视图：深色输出区、等宽字体、自动滚动与滚轮回看。"""

    def __init__(
        self,
        lines=None,
        *,
        title: str = "",
        text: str | None = None,
        prompt: str = "$ ",
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._entries: list[dict] = []
        self._title = str(title or "")
        self._prompt = str(prompt if prompt is not None else "$ ")
        self._scroll = 0.0
        self._content_height = 0.0
        self._view_height = 0.0
        self._auto_bottom = True
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMinimumHeight(int(round(float(self.token("ElTerminalViewMinHeight")))))
        if isinstance(lines, str):
            self.append_text(lines)
        elif lines:
            for item in lines:
                if isinstance(item, dict):
                    self.append_line(item.get("text", ""), item.get("stream", "stdout"))
                else:
                    self.append_line(str(item))
        if text is not None:
            self.append_text(str(text))
        self._refresh()

    # -- 数据 -------------------------------------------------------------
    @staticmethod
    def _normalize_stream(stream) -> str:
        text = str(stream or "stdout").strip().lower()
        return text if text in ("stdout", "stderr", "system") else "stdout"

    def append_line(self, text: str, stream: str = "stdout") -> None:
        """追加一行输出（stream：``stdout`` / ``stderr`` / ``system``）。"""
        self._entries.append({
            "text": str(text if text is not None else ""),
            "stream": self._normalize_stream(stream),
        })
        self._auto_bottom = True
        self._refresh()

    def append_text(self, text: str, stream: str = "stdout") -> None:
        """追加一段可能包含多行换行的文本。"""
        source = str(text if text is not None else "").replace("\r\n", "\n").replace("\r", "\n")
        if source == "":
            return
        parts = source.split("\n")
        if parts and parts[-1] == "":
            parts = parts[:-1]
        for part in parts:
            self.append_line(part, stream)
        if not parts:
            self.append_line("", stream)

    def set_text(self, text: str) -> None:
        """用一段文本替换当前全部输出。"""
        self._entries = []
        self._scroll = 0.0
        self.append_text(text)

    @property
    def text(self) -> str:
        return "\n".join(entry["text"] for entry in self._entries)

    @text.setter
    def text(self, value: str) -> None:
        self.set_text(value)

    @property
    def lines(self) -> list[str]:
        return [entry["text"] for entry in self._entries]

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self._refresh()

    @property
    def prompt(self) -> str:
        return self._prompt

    @prompt.setter
    def prompt(self, value: str) -> None:
        self._prompt = str(value if value is not None else "")
        self._refresh()

    def clear(self) -> None:
        """清空输出。"""
        self._entries = []
        self._scroll = 0.0
        self._auto_bottom = True
        self._refresh()

    # -- 布局 -------------------------------------------------------------
    def _fonts(self):
        output = self.make_font("ElTerminalViewFontSize", 400, family_token="ElFontFamilyMono")
        title = self.make_font(
            "ElTerminalViewTitleFontSize", int(self.token("ElTerminalViewTitleFontWeight"))
        )
        status = self.make_font("ElTerminalViewStatusFontSize", 400)
        return output, title, status

    def _dot_size(self) -> float:
        return max(2.0, float(self.token("ElTerminalViewFontSize")) * 0.5)

    def _header_height(self) -> float:
        _output_font, title_font, _status = self._fonts()
        title_h = QFontMetricsF(title_font).height()
        return max(self._dot_size(), title_h)

    def _output_inner_width(self, width: float) -> float:
        bw = float(self.token("ElTerminalViewBorderWidth")[0])
        pad = self.token("ElTerminalViewPadding")
        out_pad = self.token("ElTerminalViewOutputPadding")
        inner_w = width - bw * 2.0 - float(pad[0]) - float(pad[2])
        return max(1.0, inner_w - float(out_pad[0]) - float(out_pad[2]))

    def _content_measure(self, width: float) -> tuple[float, list[dict]]:
        output_font, _title_font, _status_font = self._fonts()
        metrics = QFontMetricsF(output_font)
        line_h = metrics.lineSpacing()
        line_margin = float(self.token("ElTerminalViewLineMargin")[3])
        text_w = self._output_inner_width(width)
        blocks: list[dict] = []
        y = 0.0
        for entry in self._entries:
            lines = _wrap_text(entry["text"], output_font, text_w)
            block_h = len(lines) * line_h + line_margin
            blocks.append({
                "entry": entry,
                "lines": lines,
                "top": y,
                "height": block_h,
            })
            y += block_h
        if self._entries and self._prompt:
            y += line_h
        return y, blocks

    def _total_height_for_width(self, width: float) -> float:
        bw = float(self.token("ElTerminalViewBorderWidth")[0])
        pad = self.token("ElTerminalViewPadding")
        out_pad = self.token("ElTerminalViewOutputPadding")
        header_margin = float(self.token("ElTerminalViewHeaderMargin")[3])
        content_h, _blocks = self._content_measure(width)
        return (
            bw * 2.0
            + float(pad[1])
            + float(pad[3])
            + self._header_height()
            + header_margin
            + float(out_pad[1])
            + float(out_pad[3])
            + content_h
        )

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 16.0)
        height = self._total_height_for_width(width)
        minimum = float(self.token("ElTerminalViewMinHeight"))
        maximum = float(self.token("ElTerminalViewMaxHeight"))
        height = max(minimum, min(maximum, height))
        return QSize(int(round(width)), max(1, int(round(height))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        height = self._total_height_for_width(float(width))
        minimum = float(self.token("ElTerminalViewMinHeight"))
        maximum = float(self.token("ElTerminalViewMaxHeight"))
        return max(1, int(round(max(minimum, min(maximum, height)))))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElTerminalViewBorderWidth")[0])
        pad = self.token("ElTerminalViewPadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        header_h = self._header_height()
        header_rect = QRectF(inner.left(), inner.top(), inner.width(), header_h)
        header_margin = float(self.token("ElTerminalViewHeaderMargin")[3])
        output_rect = QRectF(
            inner.left(),
            header_rect.bottom() + header_margin,
            inner.width(),
            max(0.0, inner.bottom() - (header_rect.bottom() + header_margin)),
        )
        out_pad = self.token("ElTerminalViewOutputPadding")
        output_content = QRectF(
            output_rect.left() + float(out_pad[0]),
            output_rect.top() + float(out_pad[1]),
            max(1.0, output_rect.width() - float(out_pad[0]) - float(out_pad[2])),
            max(1.0, output_rect.height() - float(out_pad[1]) - float(out_pad[3])),
        )
        content_h, blocks = self._content_measure(rect.width())
        return {
            "inner": inner,
            "header_rect": header_rect,
            "output_rect": output_rect,
            "output_content": output_content,
            "content_height": content_h,
            "blocks": blocks,
        }

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElTerminalViewBorderWidth")[0]),
            radius=float(self.token("ElTerminalViewRadius")),
        )
        info = self._layout(rect)
        output_font, title_font, status_font = self._fonts()
        output_metrics = QFontMetricsF(output_font)
        line_h = output_metrics.lineSpacing()
        header_rect = info["header_rect"]
        # 三点装饰
        dot = self._dot_size()
        dot_gap = float(self.token("ElSpacingXs"))
        dot_colors = ("Danger", "Warning", "Success")
        dot_x = header_rect.left()
        dot_cy = header_rect.center().y()
        for color_name in dot_colors:
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color(color_name)))
            painter.drawEllipse(QRectF(dot_x, dot_cy - dot / 2.0, dot, dot))
            dot_x += dot + dot_gap
        title = self._title
        if title:
            title_x = dot_x + float(self.token("ElSpacingSm"))
            status_text = (
                f"{len(self._entries)} 行" if _is_zh(self) else f"{len(self._entries)} lines"
            )
            status_w = QFontMetricsF(status_font).horizontalAdvance(status_text)
            draw_text(
                painter,
                QRectF(title_x, header_rect.top(), max(0.0, header_rect.right() - status_w - title_x - float(self.token("ElSpacingSm"))), header_rect.height()),
                title,
                title_font,
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            draw_text(
                painter,
                QRectF(header_rect.right() - status_w, header_rect.top(), status_w + 2.0, header_rect.height()),
                status_text,
                status_font,
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
        output_rect = info["output_rect"]
        paint_box(
            painter,
            output_rect,
            bg=self.color("TextPrimary"),
            border=None,
            border_width=0.0,
            radius=float(self.token("ElTerminalViewOutputRadius")),
        )
        content_rect = info["output_content"]
        if content_rect.width() <= 1 or content_rect.height() <= 1:
            return
        self._content_height = info["content_height"]
        self._view_height = content_rect.height()
        max_scroll = max(0.0, self._content_height - self._view_height)
        if self._auto_bottom:
            self._scroll = max_scroll
        else:
            self._scroll = max(0.0, min(max_scroll, self._scroll))
        painter.save()
        painter.setClipRect(content_rect)
        if not self._entries:
            draw_text(
                painter,
                content_rect,
                self.locale().text("el.common.noContent", "暂无内容"),
                self.make_font("ElTerminalViewEmptyFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            painter.restore()
            return
        painter.translate(content_rect.left(), content_rect.top() - self._scroll)
        line_margin = float(self.token("ElTerminalViewLineMargin")[3])
        stdout_color = self.color("BgBase")
        stderr_color = self.color("Danger")
        system_color = self.color("TextSecondary")
        for block in info["blocks"]:
            entry = block["entry"]
            stream = entry["stream"]
            if stream == "stderr":
                color = stderr_color
            elif stream == "system":
                color = system_color
            else:
                color = stdout_color
            for index, line in enumerate(block["lines"]):
                draw_text(
                    painter,
                    QRectF(0.0, block["top"] + index * line_h, content_rect.width(), line_h),
                    line,
                    output_font,
                    color,
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                )
        if self._prompt:
            prompt_top = info["content_height"] - line_h
            prompt_text = f"{self._prompt}\u258c"
            draw_text(
                painter,
                QRectF(0.0, prompt_top, content_rect.width(), line_h),
                prompt_text,
                output_font,
                self.color("Success"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
            )
        painter.restore()
        if self._content_height > self._view_height + 0.5:
            bar_w = max(2.0, float(self.token("ElSpacingXs")))
            thumb_h = max(float(self.token("ElSpacingLg")), self._view_height * self._view_height / self._content_height)
            ratio = self._scroll / max(1.0, self._content_height - self._view_height)
            bar_x = content_rect.right() - bar_w
            bar_y = content_rect.top() + (self._view_height - thumb_h) * ratio
            painter.setPen(Qt.PenStyle.NoPen)
            painter.setBrush(to_qcolor(self.color("TextSecondary")))
            painter.drawRoundedRect(QRectF(bar_x, bar_y, bar_w, thumb_h), bar_w / 2.0, bar_w / 2.0)

    # -- 交互 -------------------------------------------------------------
    def wheelEvent(self, event) -> None:  # noqa: N802
        if self._content_height > self._view_height + 0.5:
            output_font, _title_font, _status_font = self._fonts()
            step = QFontMetricsF(output_font).lineSpacing() * 3.0
            self._scroll += -event.angleDelta().y() / 120.0 * step
            max_scroll = max(0.0, self._content_height - self._view_height)
            self._scroll = max(0.0, min(max_scroll, self._scroll))
            self._auto_bottom = self._scroll >= max_scroll - 0.5
            self.update()
            event.accept()
            return
        super().wheelEvent(event)


# ── 15. 代理层级树 ───────────────────────────────────────────────────────────


class ElAgentTree(ElWidget):
    """代理层级树：缩进、展开箭头、状态圆点、模型 / token 信息与选中回调。"""

    def __init__(self, tree=None, *, title: str = "", parent=None) -> None:
        super().__init__(parent)
        self.agent_selected = ElSignal()
        self.changed = ElSignal()
        self._title = str(title or "")
        self._tree: list[dict] = []
        self._collapsed: set[tuple[int, ...]] = set()
        self._selected_path: tuple[int, ...] | None = None
        self._hover_path: tuple[int, ...] | None = None
        self._hover_expander: tuple[int, ...] | None = None
        self._row_layout: list[dict] = []
        policy = QSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        policy.setHeightForWidth(True)
        self.setSizePolicy(policy)
        self.setMouseTracking(True)
        if tree is not None:
            self._tree = self._normalize_tree(tree)

    # -- 数据 -------------------------------------------------------------
    def _normalize_node(self, node, default_name: str = "Agent") -> dict:
        if isinstance(node, dict):
            data = node
        elif hasattr(node, "name") or hasattr(node, "role"):
            data = {
                "name": getattr(node, "name", None),
                "role": getattr(node, "role", None),
                "status": getattr(node, "status", "Pending"),
                "model": getattr(node, "model", ""),
                "children": getattr(node, "children", None),
                "tokens": getattr(node, "tokens", None),
                "duration_ms": getattr(node, "duration_ms", None),
            }
        else:
            data = {"name": str(node)}
        name = data.get("name") or data.get("role") or default_name
        children = [self._normalize_node(child, "Agent") for child in (data.get("children") or [])]
        tokens = data.get("tokens")
        if tokens is not None:
            try:
                tokens = int(tokens)
            except (TypeError, ValueError):
                tokens = None
        return {
            "name": str(name),
            "role": str(data.get("role", "") or name),
            "status": _normalize_agent_status(data.get("status")),
            "model": str(data.get("model", "") or ""),
            "children": children,
            "tokens": tokens,
            "duration_ms": data.get("duration_ms"),
        }

    def _normalize_tree(self, tree) -> list[dict]:
        if tree is None:
            return []
        if isinstance(tree, (list, tuple)):
            return [self._normalize_node(item) for item in tree]
        return [self._normalize_node(tree)]

    @property
    def title(self) -> str:
        return self._title

    @title.setter
    def title(self, value: str) -> None:
        self._title = str(value or "")
        self.updateGeometry()
        self._refresh()

    @property
    def agents(self) -> list[dict]:
        return copy.deepcopy(self._tree)

    @agents.setter
    def agents(self, values) -> None:
        self.set_tree(values)

    @property
    def selected_agent(self) -> tuple[int, ...] | None:
        return self._selected_path

    @selected_agent.setter
    def selected_agent(self, path) -> None:
        self._selected_path = tuple(path) if path is not None else None
        self.update()

    def set_tree(self, tree) -> None:
        """替换代理树数据并重置折叠 / 选中状态。"""
        self._tree = self._normalize_tree(tree)
        self._collapsed = set()
        self._selected_path = None
        self._hover_path = None
        self._hover_expander = None
        self._row_layout = []
        self.updateGeometry()
        self._refresh()
        self.changed.emit()

    def expand_all(self) -> None:
        self._collapsed = set()
        self._row_layout = []
        self.updateGeometry()
        self._refresh()

    def collapse_all(self) -> None:
        collapsed: set[tuple[int, ...]] = set()

        def walk(nodes: list[dict], prefix: tuple[int, ...]) -> None:
            for index, node in enumerate(nodes):
                path = prefix + (index,)
                if node["children"]:
                    collapsed.add(path)
                    walk(node["children"], path)

        walk(self._tree, ())
        self._collapsed = collapsed
        self._row_layout = []
        self.updateGeometry()
        self._refresh()

    def toggle_path(self, path) -> None:
        path = tuple(path)
        if path in self._collapsed:
            self._collapsed.discard(path)
        else:
            self._collapsed.add(path)
        self._row_layout = []
        self.updateGeometry()
        self._refresh()

    def _visible_rows(self) -> list[dict]:
        rows: list[dict] = []

        def walk(nodes: list[dict], depth: int, prefix: tuple[int, ...]) -> None:
            for index, node in enumerate(nodes):
                path = prefix + (index,)
                has_children = bool(node["children"])
                expanded = has_children and path not in self._collapsed
                rows.append({
                    "node": node,
                    "path": path,
                    "depth": depth,
                    "has_children": has_children,
                    "expanded": expanded,
                })
                if has_children and expanded:
                    walk(node["children"], depth + 1, path)

        walk(self._tree, 0, ())
        return rows

    def _status_label(self, status: str) -> str:
        zh = _is_zh(self)
        mapping = {
            "Pending": "等待中" if zh else "Pending",
            "Running": "运行中" if zh else "Running",
            "Done": "已完成" if zh else "Done",
            "Error": "失败" if zh else "Error",
        }
        return mapping.get(status, status)

    @staticmethod
    def _status_color_name(status: str) -> str:
        return {"Pending": "Info", "Running": "Primary", "Done": "Success", "Error": "Danger"}.get(
            status, "Info"
        )

    # -- 布局 -------------------------------------------------------------
    def _layout(self, rect: QRectF) -> dict:
        bw = float(self.token("ElAgentTreeBorderWidth")[0])
        pad = self.token("ElAgentTreePadding")
        inner = rect.adjusted(bw + float(pad[0]), bw + float(pad[1]), -(bw + float(pad[2])), -(bw + float(pad[3])))
        y = inner.top()
        title_font = self.make_font("ElAgentTreeTitleFontSize", int(self.token("ElAgentTreeTitleFontWeight")))
        summary_font = self.make_font("ElAgentTreeSummaryFontSize", 400)
        header_rect = QRectF()
        summary_text = ""
        if self._title:
            header_h = max(QFontMetricsF(title_font).height(), QFontMetricsF(summary_font).height())
            header_rect = QRectF(inner.left(), y, inner.width(), header_h)
            row_count = len(self._visible_rows())
            summary_text = f"{row_count} 个代理" if _is_zh(self) else f"{row_count} agents"
            y += header_h + float(self.token("ElAgentTreeHeaderMargin")[3])
        expander_size = float(self.token("ElAgentTreeExpanderSize"))
        arrow_size = float(self.token("ElAgentTreeArrowSize"))
        expander_margin = self.token("ElAgentTreeExpanderMargin")
        row_pad = self.token("ElAgentTreeRowPadding")
        indent = float(self.token("ElAgentTreeIndent")[0])
        dot_size = float(self.token("ElAgentTreeStatusDotSize"))
        title_gap = float(self.token("ElAgentTreeTitleGap")[0])
        node_font = self.make_font(
            "ElAgentTreeNodeTitleFontSize", int(self.token("ElAgentTreeNodeTitleFontWeight"))
        )
        node_metrics = QFontMetricsF(node_font)
        status_font = self.make_font("ElAgentTreeStatusFontSize", 400)
        status_metrics = QFontMetricsF(status_font)
        detail_font = self.make_font("ElAgentTreeDetailFontSize", 400)
        detail_metrics = QFontMetricsF(detail_font)
        detail_margin = float(self.token("ElAgentTreeDetailMargin")[1])
        duration_font = self.make_font("ElAgentTreeDurationFontSize", 400)
        duration_metrics = QFontMetricsF(duration_font)
        duration_gap = float(self.token("ElAgentTreeDurationGap")[0])
        status_gap = float(self.token("ElAgentTreeStatusGap")[0])
        rows: list[dict] = []
        line1_h = max(expander_size, node_metrics.height(), status_metrics.height(), duration_metrics.height())
        for row in self._visible_rows():
            node = row["node"]
            depth = row["depth"]
            row_left = inner.left() + depth * indent
            row_width = max(1.0, inner.right() - row_left)
            detail_parts: list[str] = []
            if node["model"]:
                detail_parts.append(node["model"])
            if node["tokens"] is not None:
                detail_parts.append(
                    f"{_format_number(node['tokens'])} tokens"
                )
            detail_text = " · ".join(detail_parts)
            detail_h = detail_metrics.height() if detail_text else 0.0
            row_h = float(row_pad[1]) + float(row_pad[3]) + line1_h + (detail_margin + detail_h if detail_text else 0.0)
            row_rect = QRectF(row_left, y, row_width, row_h)
            expander_rect = QRectF(
                row_left + float(row_pad[0]),
                y + float(row_pad[1]) + (line1_h - expander_size) / 2.0,
                expander_size,
                expander_size,
            )
            line1_top = y + float(row_pad[1])
            status_text = self._status_label(node["status"])
            status_color = self._status_color_name(node["status"])
            status_w = status_metrics.horizontalAdvance(status_text)
            right = row_rect.right() - float(row_pad[2])
            status_rect = QRectF(right - status_w, line1_top, status_w + 2.0, line1_h)
            right -= status_w
            duration_text = _format_duration(node.get("duration_ms")) if node.get("duration_ms") is not None else ""
            duration_rect = QRectF()
            if duration_text:
                duration_w = duration_metrics.horizontalAdvance(duration_text)
                right -= duration_gap
                duration_rect = QRectF(right - duration_w, line1_top, duration_w + 2.0, line1_h)
                right -= duration_w
            x = expander_rect.right() + float(expander_margin[2])
            dot_rect = QRectF(x, line1_top + (line1_h - dot_size) / 2.0, dot_size, dot_size)
            x += dot_size + title_gap
            title_rect = QRectF(x, line1_top, max(0.0, right - status_gap - x), line1_h)
            detail_rect = QRectF(x, line1_top + line1_h + detail_margin, max(0.0, row_rect.right() - float(row_pad[2]) - x), detail_h)
            rows.append({
                "node": node,
                "path": row["path"],
                "depth": depth,
                "row_rect": row_rect,
                "expander_rect": expander_rect,
                "expander_margin": expander_margin,
                "has_children": row["has_children"],
                "expanded": row["expanded"],
                "dot_rect": dot_rect,
                "status_text": status_text,
                "status_rect": status_rect,
                "status_color": status_color,
                "duration_text": duration_text,
                "duration_rect": duration_rect,
                "title_rect": title_rect,
                "detail_text": detail_text,
                "detail_rect": detail_rect,
            })
            y += row_h
        total_h = y - rect.top() + float(pad[3]) + bw
        return {
            "inner": inner,
            "header_rect": header_rect,
            "title_font": title_font,
            "summary_font": summary_font,
            "summary_text": summary_text,
            "rows": rows,
            "arrow_size": arrow_size,
            "node_font": node_font,
            "status_font": status_font,
            "duration_font": duration_font,
            "detail_font": detail_font,
            "height": max(total_h, float(pad[1]) + float(pad[3]) + bw * 2.0),
        }

    def sizeHint(self) -> QSize:  # noqa: N802
        width = _preferred_width(self, 15.0)
        info = self._layout(QRectF(0.0, 0.0, width, 0.0))
        return QSize(int(round(width)), max(1, int(round(info["height"]))))

    def heightForWidth(self, width: int) -> int:  # noqa: N802
        info = self._layout(QRectF(0.0, 0.0, float(width), 0.0))
        return max(1, int(round(info["height"])))

    def hasHeightForWidth(self) -> bool:  # noqa: N802
        return True

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        paint_box(
            painter,
            rect,
            bg=self.color("BgBase"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElAgentTreeBorderWidth")[0]),
            radius=float(self.token("ElAgentTreeRadius")),
        )
        info = self._layout(rect)
        self._row_layout = info["rows"]
        if self._title:
            header = info["header_rect"]
            summary_w = QFontMetricsF(info["summary_font"]).horizontalAdvance(info["summary_text"])
            draw_text(
                painter,
                header,
                self._title,
                info["title_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            draw_text(
                painter,
                QRectF(header.right() - summary_w, header.top(), summary_w + 2.0, header.height()),
                info["summary_text"],
                info["summary_font"],
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
        if not info["rows"]:
            empty_margin = self.token("ElAgentTreeEmptyMargin")
            draw_text(
                painter,
                info["inner"].adjusted(empty_margin[0], empty_margin[1], -empty_margin[2], -empty_margin[3]),
                self.locale().text("el.common.noData", "无数据"),
                self.make_font("ElAgentTreeEmptyFontSize", 400),
                self.color("TextSecondary"),
                align=Qt.AlignmentFlag.AlignCenter,
            )
            return
        row_radius = float(self.token("ElAgentTreeRowRadius"))
        expander_radius = float(self.token("ElAgentTreeExpanderRadius"))
        for row in info["rows"]:
            path = row["path"]
            row_rect = row["row_rect"]
            if path == self._selected_path:
                paint_box(
                    painter,
                    row_rect,
                    bg=self.color("PrimaryLight9"),
                    border=None,
                    border_width=0.0,
                    radius=row_radius,
                )
            elif path == self._hover_path:
                paint_box(
                    painter,
                    row_rect,
                    bg=self.color("FillLight"),
                    border=None,
                    border_width=0.0,
                    radius=row_radius,
                )
            expander_rect = row["expander_rect"]
            if row["has_children"]:
                if path == self._hover_expander:
                    paint_box(
                        painter,
                        expander_rect,
                        bg=self.color("FillDark"),
                        border=None,
                        border_width=0.0,
                        radius=expander_radius,
                    )
                arrow = info["arrow_size"]
                ElIcons.paint(
                    painter,
                    QRectF(
                        expander_rect.center().x() - arrow / 2.0,
                        expander_rect.center().y() - arrow / 2.0,
                        arrow,
                        arrow,
                    ),
                    "caret-bottom" if row["expanded"] else "caret-right",
                    self.color("TextSecondary"),
                )
            node = row["node"]
            status = node["status"]
            status_color = self.color(row["status_color"])
            dot_rect = row["dot_rect"]
            dot_border = float(self.token("ElAgentTreeStatusDotBorderWidth"))
            if status == "Pending":
                painter.setPen(QPen(to_qcolor(status_color), dot_border))
                painter.setBrush(Qt.BrushStyle.NoBrush)
                painter.drawEllipse(dot_rect)
            elif status == "Running":
                painter.setPen(QPen(to_qcolor(self.color("PrimaryLight5")), dot_border))
                painter.setBrush(to_qcolor(self.color("Primary")))
                painter.drawEllipse(dot_rect)
            elif status == "Done":
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(self.color("Success")))
                painter.drawEllipse(dot_rect)
            else:
                painter.setPen(Qt.PenStyle.NoPen)
                painter.setBrush(to_qcolor(self.color("Danger")))
                painter.drawEllipse(dot_rect)
            draw_text(
                painter,
                row["title_rect"],
                node["name"],
                info["node_font"],
                self.color("TextPrimary"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
            draw_text(
                painter,
                row["status_rect"],
                row["status_text"],
                info["status_font"],
                status_color,
                align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
            )
            if row["duration_text"]:
                draw_text(
                    painter,
                    row["duration_rect"],
                    row["duration_text"],
                    info["duration_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
            if row["detail_text"]:
                draw_text(
                    painter,
                    row["detail_rect"],
                    row["detail_text"],
                    info["detail_font"],
                    self.color("TextSecondary"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                    elide=True,
                )

    # -- 交互 -------------------------------------------------------------
    def _row_at(self, pos: QPointF) -> dict | None:
        if not self._row_layout and self._tree:
            self._row_layout = self._layout(QRectF(self.rect()))["rows"]
        for row in self._row_layout:
            if row["row_rect"].contains(pos):
                return row
        return None

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        pos = event.position()
        row = self._row_at(pos)
        hover_path = row["path"] if row is not None else None
        hover_expander = None
        if row is not None and row["has_children"] and row["expander_rect"].contains(pos):
            hover_expander = row["path"]
        changed = False
        if hover_path != self._hover_path:
            self._hover_path = hover_path
            changed = True
        if hover_expander != self._hover_expander:
            self._hover_expander = hover_expander
            changed = True
        if changed:
            self.setCursor(
                Qt.CursorShape.PointingHandCursor if (hover_path is not None) else Qt.CursorShape.ArrowCursor
            )
            self.update()
        super().mouseMoveEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._hover_path is not None or self._hover_expander is not None:
            self._hover_path = None
            self._hover_expander = None
            self.setCursor(Qt.CursorShape.ArrowCursor)
            self.update()
        super().leaveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if event.button() == Qt.MouseButton.LeftButton:
            pos = event.position()
            row = self._row_at(pos)
            if row is not None:
                if row["has_children"] and row["expander_rect"].contains(pos):
                    self.toggle_path(row["path"])
                    event.accept()
                    return
                self._selected_path = row["path"]
                self.update()
                self.agent_selected.emit(row["path"])
                event.accept()
                return
        super().mouseReleaseEvent(event)
