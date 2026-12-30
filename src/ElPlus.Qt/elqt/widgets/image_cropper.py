"""图片裁剪（ElImageCropper）：缩放、平移、8 手柄裁剪框与输出裁剪图。"""

from __future__ import annotations

from PySide6.QtCore import QEvent, QPointF, QRect, QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QImage, QPainter, QPainterPath, QPen, QPixmap
from PySide6.QtWidgets import QSizePolicy

from .._signal import ElSignal
from ..icons import ElIcons
from ..painting import draw_text, paint_box, to_qcolor
from ..widget_base import ElWidget


def _clamp(value: float, low: float, high: float) -> float:
    """把数值钳制到闭区间 [low, high]。"""
    return max(low, min(high, value))


class ElImageCropper(ElWidget):
    """图片裁剪器（对应 ``ElImageCropper``）：支持固定比例、缩放手柄与输出尺寸。"""

    changed = ElSignal()
    image_changed = ElSignal()

    _ZOOM_MIN = 0.1
    _ZOOM_MAX = 10.0
    _HANDLE_ORDER = ("tl", "tr", "bl", "br", "t", "b", "l", "r")

    def __init__(
        self,
        source=None,
        *,
        aspect_ratio: float | None = None,
        min_width: float | None = None,
        min_height: float | None = None,
        zoom_step: float | None = None,
        output_width: int | None = None,
        output_height: int | None = None,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._image: QImage | None = None
        self._aspect_ratio = None
        self._min_width = None if min_width is None else max(0.0, float(min_width))
        self._min_height = None if min_height is None else max(0.0, float(min_height))
        self._zoom_step = None if zoom_step is None else abs(float(zoom_step))
        self._output_width = None if output_width is None else max(1, int(output_width))
        self._output_height = None if output_height is None else max(1, int(output_height))
        self._zoom = 1.0
        self._offset = QPointF(0.0, 0.0)
        self._crop = QRectF()
        self._drag_mode: str | None = None
        self._drag_handle = ""
        self._drag_start_view = QPointF()
        self._drag_start_crop = QRectF()
        self._drag_start_offset = QPointF()
        self._drag_start_image_point = QPointF()
        if aspect_ratio is not None:
            ratio = float(aspect_ratio)
            self._aspect_ratio = ratio if ratio > 0 else None
        self.setMouseTracking(True)
        self.setFocusPolicy(Qt.FocusPolicy.StrongFocus)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        self.setCursor(Qt.CursorShape.ArrowCursor)
        if source is not None:
            self.load_image(source)

    # -- 令牌 -------------------------------------------------------------
    def _handle_size(self) -> float:
        return float(self.token("ElImageCropperHandleSize"))

    def _mask_opacity(self) -> float:
        return _clamp(float(self.token("ElImageCropperMaskOpacity")), 0.0, 1.0)

    def _min_token(self) -> float:
        return float(self.token("ElImageCropperMinSize"))

    def _zoom_step_value(self) -> float:
        if self._zoom_step is not None and self._zoom_step > 0:
            return self._zoom_step
        return float(self.token("ElImageCropperZoomStep"))

    def _min_w(self) -> float:
        if self._min_width is not None:
            return self._min_width
        return self._min_token()

    def _min_h(self) -> float:
        if self._min_height is not None:
            return self._min_height
        return self._min_token()

    # -- 图像加载 ---------------------------------------------------------
    @property
    def image(self) -> QImage | None:
        """当前原图（QImage），无图时为 None。"""
        return self._image

    def load_image(self, source) -> bool:
        """加载图片：支持本地路径字符串、QPixmap 或 QImage。"""
        if source is None:
            return self.set_image(None)
        if isinstance(source, QPixmap):
            return self.set_image(source.toImage() if not source.isNull() else None)
        if isinstance(source, QImage):
            return self.set_image(source)
        if isinstance(source, str):
            if not source:
                return self.set_image(None)
            image = QImage(source)
            if image.isNull():
                return self.set_image(None)
            return self.set_image(image)
        return False

    def set_image(self, image) -> bool:
        """直接设置 QImage / QPixmap（传 None 清空图片）。"""
        if isinstance(image, QPixmap):
            image = image.toImage()
        if isinstance(image, QImage) and not image.isNull():
            new_image = QImage(image)
        else:
            new_image = None
        self._image = new_image
        self._zoom = 1.0
        self._offset = QPointF(0.0, 0.0)
        self._drag_mode = None
        self._crop = self._default_crop()
        self.updateGeometry()
        self.update()
        self.image_changed.emit()
        self.changed.emit(self.crop_rect)
        return new_image is not None

    def clear(self) -> None:
        """清空图片。"""
        self.set_image(None)

    # -- 参数属性 ---------------------------------------------------------
    @property
    def aspect_ratio(self) -> float | None:
        """固定裁剪宽高比（width / height）；None 表示自由比例。"""
        return self._aspect_ratio

    @aspect_ratio.setter
    def aspect_ratio(self, value) -> None:
        if value is None:
            new_ratio = None
        else:
            ratio = float(value)
            new_ratio = ratio if ratio > 0 else None
        if new_ratio == self._aspect_ratio:
            return
        self._aspect_ratio = new_ratio
        if self._image is not None:
            self._crop = self._default_crop()
            self.update()
            self.changed.emit(self.crop_rect)

    @property
    def min_width(self) -> float | None:
        return self._min_width

    @min_width.setter
    def min_width(self, value) -> None:
        self._min_width = None if value is None else max(0.0, float(value))
        self._apply_crop_constraint()

    @property
    def min_height(self) -> float | None:
        return self._min_height

    @min_height.setter
    def min_height(self, value) -> None:
        self._min_height = None if value is None else max(0.0, float(value))
        self._apply_crop_constraint()

    @property
    def zoom_step(self) -> float:
        """缩放步长（默认取 ``ElImageCropperZoomStep`` 令牌）。"""
        return self._zoom_step_value()

    @zoom_step.setter
    def zoom_step(self, value) -> None:
        self._zoom_step = None if value is None else abs(float(value))
        self.update()

    @property
    def output_width(self) -> int | None:
        return self._output_width

    @output_width.setter
    def output_width(self, value) -> None:
        self._output_width = None if value is None else max(1, int(value))

    @property
    def output_height(self) -> int | None:
        return self._output_height

    @output_height.setter
    def output_height(self, value) -> None:
        self._output_height = None if value is None else max(1, int(value))

    # -- 视图变换 ---------------------------------------------------------
    def _image_size(self) -> tuple[float, float]:
        if self._image is None or self._image.isNull():
            return 0.0, 0.0
        return float(self._image.width()), float(self._image.height())

    def _fit_scale(self) -> float:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0 or self.width() <= 0 or self.height() <= 0:
            return 1.0
        return min(float(self.width()) / iw, float(self.height()) / ih)

    def _display_scale(self) -> float:
        return self._fit_scale() * self._zoom

    def _display_rect(self) -> QRectF:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            return QRectF()
        scale = self._display_scale()
        cx = self.width() / 2.0 + self._offset.x()
        cy = self.height() / 2.0 + self._offset.y()
        w = iw * scale
        h = ih * scale
        return QRectF(cx - w / 2.0, cy - h / 2.0, w, h)

    def _image_to_view(self, rect: QRectF) -> QRectF:
        display = self._display_rect()
        scale = self._display_scale()
        return QRectF(
            display.left() + rect.x() * scale,
            display.top() + rect.y() * scale,
            rect.width() * scale,
            rect.height() * scale,
        )

    def _point_to_image(self, pos: QPointF) -> QPointF:
        display = self._display_rect()
        scale = self._display_scale()
        if scale <= 0:
            return QPointF(0.0, 0.0)
        return QPointF((pos.x() - display.left()) / scale, (pos.y() - display.top()) / scale)

    def _clamp_offset(self) -> None:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            self._offset = QPointF(0.0, 0.0)
            return
        scale = self._display_scale()
        disp_w = iw * scale
        disp_h = ih * scale
        slack_x = max(0.0, (disp_w - self.width()) / 2.0)
        slack_y = max(0.0, (disp_h - self.height()) / 2.0)
        self._offset = QPointF(
            _clamp(self._offset.x(), -slack_x, slack_x),
            _clamp(self._offset.y(), -slack_y, slack_y),
        )

    @property
    def zoom(self) -> float:
        """当前缩放倍数（0.1 ~ 10.0）。"""
        return self._zoom

    @zoom.setter
    def zoom(self, value) -> None:
        self.set_zoom(value)

    def set_zoom(self, value: float, *, anchor: QPointF | None = None, emit: bool = True) -> None:
        """设置缩放倍数；默认围绕控件中心缩放并保持锚点下的图像位置。"""
        try:
            new_zoom = _clamp(float(value), self._ZOOM_MIN, self._ZOOM_MAX)
        except (TypeError, ValueError):
            return
        if abs(new_zoom - self._zoom) < 1e-9:
            return
        old_zoom = self._zoom
        factor = new_zoom / old_zoom
        if anchor is None:
            anchor = QPointF(self.width() / 2.0, self.height() / 2.0)
        center = QPointF(self.width() / 2.0, self.height() / 2.0)
        dx = anchor.x() - center.x() - self._offset.x()
        dy = anchor.y() - center.y() - self._offset.y()
        self._offset = QPointF(
            self._offset.x() + dx * (1.0 - factor),
            self._offset.y() + dy * (1.0 - factor),
        )
        self._zoom = new_zoom
        self._clamp_offset()
        self.update()
        if emit:
            self.changed.emit(self.crop_rect)

    def zoom_in(self) -> None:
        """放大一个步长。"""
        self.set_zoom(self._zoom + self._zoom_step_value())

    def zoom_out(self) -> None:
        """缩小一个步长。"""
        self.set_zoom(self._zoom - self._zoom_step_value())

    @property
    def offset(self) -> QPointF:
        """图像相对居中位置的平移（视图像素，默认 (0, 0)）。"""
        return QPointF(self._offset)

    @offset.setter
    def offset(self, value) -> None:
        if isinstance(value, QPointF):
            self._offset = QPointF(value)
        else:
            self._offset = QPointF(float(value[0]), float(value[1]))
        self._clamp_offset()
        self.update()
        self.changed.emit(self.crop_rect)

    # -- 裁剪区域 ---------------------------------------------------------
    def _fit_rect_to_ratio(self, rect: QRectF) -> QRectF:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            return QRectF()
        bounds = QRectF(0.0, 0.0, iw, ih)
        r = QRectF(rect).normalized().intersected(bounds)
        if r.width() <= 1e-6 or r.height() <= 1e-6:
            return self._default_crop()
        min_w = min(self._min_w(), iw)
        min_h = min(self._min_h(), ih)
        ratio = self._aspect_ratio
        if ratio is None:
            w = _clamp(r.width(), min_w, iw)
            h = _clamp(r.height(), min_h, ih)
            cx = _clamp(r.center().x(), w / 2.0, iw - w / 2.0)
            cy = _clamp(r.center().y(), h / 2.0, ih - h / 2.0)
            return QRectF(cx - w / 2.0, cy - h / 2.0, w, h)
        max_w = min(iw, ih * ratio)
        if max_w <= 1e-6:
            return QRectF(0.0, 0.0, iw, ih)
        min_w_eff = min(max(min_w, min_h * ratio), max_w)
        w = _clamp(max(r.width(), r.height() * ratio), min_w_eff, max_w)
        h = w / ratio
        cx = _clamp(r.center().x(), w / 2.0, iw - w / 2.0)
        cy = _clamp(r.center().y(), h / 2.0, ih - h / 2.0)
        return QRectF(cx - w / 2.0, cy - h / 2.0, w, h)

    def _default_crop(self) -> QRectF:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            return QRectF()
        return self._fit_rect_to_ratio(QRectF(0.0, 0.0, iw, ih))

    def _apply_crop_constraint(self) -> None:
        if self._image is None:
            return
        new_crop = self._fit_rect_to_ratio(self._crop)
        if new_crop != self._crop:
            self._crop = new_crop
            self.update()
            self.changed.emit(self.crop_rect)

    @property
    def crop_rect(self) -> QRect:
        """当前裁剪框（原图像素坐标，整数 QRect）。"""
        return self._crop_rect_int()

    @crop_rect.setter
    def crop_rect(self, value) -> None:
        self.set_crop_rect(value, emit=True)

    def set_crop_rect(self, rect, *, emit: bool = True) -> None:
        """设置裁剪框（原图像素坐标），自动钳制到图片范围与最小尺寸 / 比例。"""
        if self._image is None:
            self._crop = QRectF()
            return
        if isinstance(rect, QRectF):
            source = QRectF(rect)
        else:
            source = QRectF(rect)
        new_crop = self._fit_rect_to_ratio(source)
        changed = new_crop != self._crop
        self._crop = new_crop
        self.update()
        if changed and emit:
            self.changed.emit(self.crop_rect)

    # -- 输出 -------------------------------------------------------------
    def _crop_rect_int(self) -> QRect:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0 or self._crop.isEmpty():
            return QRect()
        x = int(round(self._crop.left()))
        y = int(round(self._crop.top()))
        w = int(round(self._crop.width()))
        h = int(round(self._crop.height()))
        x = max(0, min(int(iw) - 1, x))
        y = max(0, min(int(ih) - 1, y))
        w = max(1, min(int(iw) - x, w))
        h = max(1, min(int(ih) - y, h))
        return QRect(x, y, w, h)

    def cropped_image(self) -> QImage:
        """返回裁剪后的 QImage（按 ``output_width`` / ``output_height`` 缩放）。"""
        if self._image is None or self._image.isNull():
            return QImage()
        rect = self._crop_rect_int()
        if rect.isEmpty():
            return QImage()
        source = self._image.copy(rect)
        if source.isNull():
            return QImage()
        if self._output_width is None and self._output_height is None:
            return source
        sw, sh = source.width(), source.height()
        if self._output_width is not None and self._output_height is not None:
            tw, th = self._output_width, self._output_height
        elif self._output_width is not None:
            tw = self._output_width
            th = max(1, int(round(tw * sh / max(1, sw))))
        else:
            th = self._output_height
            tw = max(1, int(round(th * sw / max(1, sh))))
        return source.scaled(
            tw,
            th,
            Qt.AspectRatioMode.IgnoreAspectRatio,
            Qt.TransformationMode.SmoothTransformation,
        )

    def reset(self) -> None:
        """重置缩放、平移与裁剪框为默认值。"""
        self._zoom = 1.0
        self._offset = QPointF(0.0, 0.0)
        self._crop = self._default_crop()
        self._drag_mode = None
        self.update()
        self.changed.emit(self.crop_rect)

    # -- 手柄几何 ---------------------------------------------------------
    def _crop_view_rect(self) -> QRectF:
        return self._image_to_view(self._crop)

    def _handle_centers(self) -> dict[str, QPointF]:
        crop = self._crop_view_rect()
        center = crop.center()
        return {
            "tl": crop.topLeft(),
            "tr": crop.topRight(),
            "bl": crop.bottomLeft(),
            "br": crop.bottomRight(),
            "t": QPointF(center.x(), crop.top()),
            "b": QPointF(center.x(), crop.bottom()),
            "l": QPointF(crop.left(), center.y()),
            "r": QPointF(crop.right(), center.y()),
        }

    def _handle_at(self, pos: QPointF) -> str:
        if self._image is None or self._crop.isEmpty():
            return ""
        tolerance = self._handle_size() / 2.0 + float(self.token("ElSpacingXs"))
        centers = self._handle_centers()
        for name in self._HANDLE_ORDER:
            center = centers[name]
            if abs(pos.x() - center.x()) <= tolerance and abs(pos.y() - center.y()) <= tolerance:
                return name
        return ""

    def _crop_view_contains(self, pos: QPointF) -> bool:
        if self._crop.isEmpty():
            return False
        return self._crop_view_rect().contains(pos)

    @staticmethod
    def _cursor_for_handle(name: str) -> Qt.CursorShape:
        if name in ("tl", "br"):
            return Qt.CursorShape.SizeFDiagCursor
        if name in ("tr", "bl"):
            return Qt.CursorShape.SizeBDiagCursor
        if name in ("t", "b"):
            return Qt.CursorShape.SizeVerCursor
        if name in ("l", "r"):
            return Qt.CursorShape.SizeHorCursor
        return Qt.CursorShape.ArrowCursor

    # -- 尺寸 -------------------------------------------------------------
    def sizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElMessageBoxWidth"))))
        height = int(round(float(self.token("ElControlHeightLarge")) * 7.5))
        return QSize(width, height)

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        width = int(round(float(self.token("ElSpacingXxl")) * 8.0 + float(self.token("ElSpacingSm"))))
        height = int(round(float(self.token("ElControlHeightLarge")) * 4.0))
        return QSize(width, height)

    # -- 占位绘制 ---------------------------------------------------------
    def _paint_placeholder(self, painter: QPainter, rect: QRectF) -> None:
        icon_size = float(self.token("ElImagePlaceholderIconSize"))
        font = self.make_font("ElFontSizeBase", 400)
        text = self.locale().text("el.imageCropper.placeholder", "请选择图片")
        metrics = QFontMetricsF(font)
        gap = float(self.token("ElSpacingSm"))
        total_h = icon_size + gap + metrics.height()
        top = rect.center().y() - total_h / 2.0
        icon_rect = QRectF(rect.center().x() - icon_size / 2.0, top, icon_size, icon_size)
        ElIcons.paint(painter, icon_rect, "picture", self.color("TextPlaceholder"))
        draw_text(
            painter,
            QRectF(rect.left(), top + icon_size + gap, rect.width(), metrics.height()),
            text,
            font,
            self.color("TextPlaceholder"),
            align=Qt.AlignmentFlag.AlignHCenter | Qt.AlignmentFlag.AlignVCenter,
            elide=True,
        )

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        rect = QRectF(self.rect())
        radius = float(self.token("ElCardRadius"))
        paint_box(
            painter,
            rect,
            bg=self.color("FillLight"),
            border=self.color("BorderLight"),
            border_width=float(self.token("ElCardBorderWidth")[0]),
            radius=radius,
        )
        if self._image is None or self._image.isNull():
            self._paint_placeholder(painter, rect)
            return
        painter.save()
        clip = QPainterPath()
        clip.addRoundedRect(rect, radius, radius)
        painter.setClipPath(clip)
        painter.setRenderHint(QPainter.RenderHint.SmoothPixmapTransform, True)
        painter.drawImage(
            self._display_rect(),
            self._image,
            QRectF(self._image.rect()),
        )
        crop_view = self._crop_view_rect()
        # 裁剪框外部半透明遮罩
        mask_path = QPainterPath()
        mask_path.setFillRule(Qt.FillRule.OddEvenFill)
        mask_path.addRect(rect)
        mask_path.addRect(crop_view)
        mask_color = to_qcolor(self.color("Black"))
        mask_color.setAlphaF(self._mask_opacity())
        painter.fillPath(mask_path, mask_color)
        # 裁剪框边线
        border_width = float(self.token("ElPopupBorderWidth")[0])
        pen = QPen(to_qcolor(self.color("White")))
        pen.setWidthF(border_width)
        painter.setPen(pen)
        painter.setBrush(Qt.BrushStyle.NoBrush)
        painter.drawRect(crop_view)
        # 8 个拖拽手柄
        handle_size = self._handle_size()
        half = handle_size / 2.0
        handle_radius = float(self.token("ElCornerRadiusSmall"))
        for center in self._handle_centers().values():
            handle_rect = QRectF(
                center.x() - half,
                center.y() - half,
                handle_size,
                handle_size,
            )
            paint_box(
                painter,
                handle_rect,
                bg=self.color("White"),
                border=self.color("Primary"),
                border_width=border_width,
                radius=handle_radius,
            )
        painter.restore()

    # -- 交互 -------------------------------------------------------------
    def _set_crop_internal(self, new_rect: QRectF, *, emit: bool = True) -> None:
        if new_rect.width() <= 0 or new_rect.height() <= 0:
            return
        old = self._crop
        if (
            abs(new_rect.x() - old.x()) < 1e-4
            and abs(new_rect.y() - old.y()) < 1e-4
            and abs(new_rect.width() - old.width()) < 1e-4
            and abs(new_rect.height() - old.height()) < 1e-4
        ):
            return
        self._crop = QRectF(new_rect)
        self.update()
        if emit:
            self.changed.emit(self.crop_rect)

    def _resize_handle(self, name: str, mouse: QPointF, start: QRectF) -> QRectF:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            return QRectF(start)
        min_w = min(self._min_w(), iw)
        min_h = min(self._min_h(), ih)
        ratio = self._aspect_ratio
        left, top, right, bottom = start.left(), start.top(), start.right(), start.bottom()
        if name in ("tl", "tr", "bl", "br"):
            anchor_x = right if name in ("tl", "bl") else left
            anchor_y = bottom if name in ("tl", "tr") else top
            sx = -1.0 if name in ("tl", "bl") else 1.0
            sy = -1.0 if name in ("tl", "tr") else 1.0
            max_w = anchor_x if sx < 0 else iw - anchor_x
            max_h = anchor_y if sy < 0 else ih - anchor_y
            raw_w = max(0.0, (mouse.x() - anchor_x) * sx)
            raw_h = max(0.0, (mouse.y() - anchor_y) * sy)
            if ratio:
                w_limit = min(max_w, max_h * ratio)
                if w_limit <= 1e-6:
                    return QRectF(start)
                min_w_eff = min(max(min_w, min_h * ratio), w_limit)
                w = _clamp(max(raw_w, raw_h * ratio), min_w_eff, w_limit)
                h = w / ratio
            else:
                w_limit = max(0.0, max_w)
                h_limit = max(0.0, max_h)
                w = _clamp(raw_w, min(min_w, w_limit), w_limit)
                h = _clamp(raw_h, min(min_h, h_limit), h_limit)
            x = anchor_x - w if sx < 0 else anchor_x
            y = anchor_y - h if sy < 0 else anchor_y
            return QRectF(x, y, w, h)
        if name in ("l", "r"):
            anchor_x = right if name == "l" else left
            max_w = anchor_x if name == "l" else iw - anchor_x
            raw_w = max(0.0, (anchor_x - mouse.x()) if name == "l" else (mouse.x() - anchor_x))
            if ratio:
                cy = (top + bottom) / 2.0
                max_h = 2.0 * min(cy, ih - cy)
                w_limit = min(max_w, max_h * ratio)
                if w_limit <= 1e-6:
                    return QRectF(start)
                min_w_eff = min(max(min_w, min_h * ratio), w_limit)
                w = _clamp(raw_w, min_w_eff, w_limit)
                h = w / ratio
                y = _clamp(cy - h / 2.0, 0.0, max(0.0, ih - h))
                x = anchor_x - w if name == "l" else anchor_x
                return QRectF(x, y, w, h)
            w = _clamp(raw_w, min(min_w, max(0.0, max_w)), max(0.0, max_w))
            x = anchor_x - w if name == "l" else anchor_x
            return QRectF(x, top, w, bottom - top)
        # t / b
        anchor_y = bottom if name == "t" else top
        max_h = anchor_y if name == "t" else ih - anchor_y
        raw_h = max(0.0, (anchor_y - mouse.y()) if name == "t" else (mouse.y() - anchor_y))
        if ratio:
            cx = (left + right) / 2.0
            max_w = 2.0 * min(cx, iw - cx)
            h_limit = min(max_h, max_w / ratio)
            if h_limit <= 1e-6:
                return QRectF(start)
            min_h_eff = min(max(min_h, min_w / ratio), h_limit)
            h = _clamp(raw_h, min_h_eff, h_limit)
            w = h * ratio
            x = _clamp(cx - w / 2.0, 0.0, max(0.0, iw - w))
            y = anchor_y - h if name == "t" else anchor_y
            return QRectF(x, y, w, h)
        h = _clamp(raw_h, min(min_h, max(0.0, max_h)), max(0.0, max_h))
        y = anchor_y - h if name == "t" else anchor_y
        return QRectF(left, y, right - left, h)

    def _move_crop_to(self, pos: QPointF) -> None:
        iw, ih = self._image_size()
        if iw <= 0 or ih <= 0:
            return
        mouse_img = self._point_to_image(pos)
        delta = mouse_img - self._drag_start_image_point
        w = self._drag_start_crop.width()
        h = self._drag_start_crop.height()
        x = _clamp(self._drag_start_crop.x() + delta.x(), 0.0, max(0.0, iw - w))
        y = _clamp(self._drag_start_crop.y() + delta.y(), 0.0, max(0.0, ih - h))
        self._set_crop_internal(QRectF(x, y, w, h))

    def _update_hover_cursor(self, pos: QPointF) -> None:
        if self._image is None or self._crop.isEmpty() or not self.isEnabled():
            self.setCursor(Qt.CursorShape.ArrowCursor)
            return
        handle = self._handle_at(pos)
        if handle:
            self.setCursor(self._cursor_for_handle(handle))
            return
        if self._crop_view_contains(pos):
            self.setCursor(Qt.CursorShape.SizeAllCursor)
            return
        self.setCursor(Qt.CursorShape.OpenHandCursor)

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        self._clamp_offset()

    def changeEvent(self, event) -> None:  # noqa: N802
        super().changeEvent(event)
        if event.type() == QEvent.Type.EnabledChange:
            self.update()

    def mousePressEvent(self, event) -> None:  # noqa: N802
        if (
            event.button() == Qt.MouseButton.LeftButton
            and self._image is not None
            and self.isEnabled()
        ):
            pos = event.position()
            handle = self._handle_at(pos)
            if handle:
                self._drag_mode = "handle"
                self._drag_handle = handle
                self._drag_start_view = pos
                self._drag_start_crop = QRectF(self._crop)
                self._drag_start_image_point = self._point_to_image(pos)
                self.setCursor(self._cursor_for_handle(handle))
                event.accept()
                return
            if self._crop_view_contains(pos):
                self._drag_mode = "move"
                self._drag_start_view = pos
                self._drag_start_crop = QRectF(self._crop)
                self._drag_start_image_point = self._point_to_image(pos)
                self.setCursor(Qt.CursorShape.SizeAllCursor)
                event.accept()
                return
            self._drag_mode = "pan"
            self._drag_start_view = pos
            self._drag_start_offset = QPointF(self._offset)
            self.setCursor(Qt.CursorShape.ClosedHandCursor)
            event.accept()
            return
        super().mousePressEvent(event)

    def mouseMoveEvent(self, event) -> None:  # noqa: N802
        if self._drag_mode is not None:
            pos = event.position()
            if self._drag_mode == "handle":
                new_crop = self._resize_handle(self._drag_handle, self._point_to_image(pos), self._drag_start_crop)
                self._set_crop_internal(new_crop)
            elif self._drag_mode == "move":
                self._move_crop_to(pos)
            elif self._drag_mode == "pan":
                delta = pos - self._drag_start_view
                self._offset = QPointF(
                    self._drag_start_offset.x() + delta.x(),
                    self._drag_start_offset.y() + delta.y(),
                )
                self._clamp_offset()
                self.update()
                self.changed.emit(self.crop_rect)
            event.accept()
            return
        self._update_hover_cursor(event.position())
        super().mouseMoveEvent(event)

    def mouseReleaseEvent(self, event) -> None:  # noqa: N802
        if self._drag_mode is not None and event.button() == Qt.MouseButton.LeftButton:
            self._drag_mode = None
            self._drag_handle = ""
            self._update_hover_cursor(event.position())
            event.accept()
            return
        super().mouseReleaseEvent(event)

    def leaveEvent(self, event) -> None:  # noqa: N802
        if self._drag_mode is None:
            self.setCursor(Qt.CursorShape.ArrowCursor)
        super().leaveEvent(event)

    def wheelEvent(self, event) -> None:  # noqa: N802
        if self._image is None or not self.isEnabled():
            super().wheelEvent(event)
            return
        delta = event.angleDelta().y()
        if delta == 0:
            super().wheelEvent(event)
            return
        step = self._zoom_step_value()
        old = self._zoom
        new = old + step if delta > 0 else old - step
        new = _clamp(new, self._ZOOM_MIN, self._ZOOM_MAX)
        if abs(new - old) > 1e-9:
            crop_view = self._crop_view_rect()
            if not crop_view.isEmpty():
                anchor = crop_view.center()
            else:
                anchor = QPointF(self.width() / 2.0, self.height() / 2.0)
            self.set_zoom(new, anchor=anchor)
        event.accept()
