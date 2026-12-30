"""表单（ElForm / ElFormItem / ElFormRule）：布局、校验规则与自动触发。"""

from __future__ import annotations

import asyncio
import inspect
import re
from dataclasses import dataclass, field
from enum import Enum
from typing import Any, Callable

from PySide6.QtCore import QRectF, QSize, Qt
from PySide6.QtGui import QFontMetricsF, QPainter
from PySide6.QtWidgets import QSizePolicy, QVBoxLayout, QWidget

from .._signal import ElSignal
from ..enums import ElFormLabelPosition, coerce_enum
from ..icons import ElIcons
from ..painting import draw_text
from ..widget_base import ElWidget


class ElFormTrigger(Enum):
    """表单校验触发时机（对应 WPF ``ElFormTrigger``）。"""

    BLUR = "Blur"
    CHANGE = "Change"
    SUBMIT = "Submit"
    ALL = "All"


class ElValidationState(Enum):
    """单个表单项的校验状态（对应 WPF ``ElValidationState``）。"""

    NONE = "None"
    VALIDATING = "Validating"
    SUCCESS = "Success"
    ERROR = "Error"


def _coerce_trigger(value) -> ElFormTrigger:
    if isinstance(value, ElFormTrigger):
        return value
    text = str(value or "").strip().lower()
    mapping = {
        "blur": ElFormTrigger.BLUR,
        "change": ElFormTrigger.CHANGE,
        "submit": ElFormTrigger.SUBMIT,
        "manual": ElFormTrigger.SUBMIT,
        "all": ElFormTrigger.ALL,
    }
    if text not in mapping:
        raise ValueError(f"未知的表单校验触发时机: {value}")
    return mapping[text]


@dataclass
class ElFormRule:
    """单条表单校验规则（对应 WPF ``ElFormRule``）。

    校验顺序：必填 → 长度 → 正则 → 数值范围 → 自定义同步校验器 → 自定义异步校验器；
    遇到第一条失败即返回该条消息。
    """

    required: bool = False
    min_length: int | None = None
    max_length: int | None = None
    pattern: str | None = None
    min: float | None = None
    max: float | None = None
    message: str | None = None
    trigger: ElFormTrigger | str = ElFormTrigger.ALL
    validator: Callable[[Any], str | None] | None = None
    async_validator: Callable[[Any], Any] | None = None

    def __post_init__(self) -> None:
        self.trigger = _coerce_trigger(self.trigger)
        if self.min_length is not None:
            self.min_length = int(self.min_length)
        if self.max_length is not None:
            self.max_length = int(self.max_length)
        if self.min is not None:
            self.min = float(self.min)
        if self.max is not None:
            self.max = float(self.max)

    @classmethod
    def require(cls, message: str | None = None) -> "ElFormRule":
        """创建一个必填规则。"""
        return cls(required=True, message=message)

    @classmethod
    def coerce(cls, rule) -> "ElFormRule":
        if isinstance(rule, ElFormRule):
            return rule
        if isinstance(rule, dict):
            data = dict(rule)
            # 兼容 Element Plus 风格字段
            if "min" in data and "min_length" not in data and isinstance(data["min"], int):
                pass
            return cls(**data)
        raise TypeError(f"无法识别的表单规则: {rule!r}")


@dataclass
class ElFormValidateResult:
    """表单整体校验结果（对应 WPF ``ElFormValidateResult``）。"""

    valid: bool
    errors: dict[str, str] = field(default_factory=dict)

    @property
    def is_valid(self) -> bool:
        return self.valid

    def get_error(self, prop: str) -> str | None:
        return self.errors.get(prop)


def _is_empty(value: Any) -> bool:
    if value is None:
        return True
    if isinstance(value, str):
        return value.strip() == ""
    if isinstance(value, (list, tuple, set, dict)):
        return len(value) == 0
    return False


def _value_length(value: Any) -> int | None:
    if isinstance(value, (str, list, tuple, set, dict)):
        return len(value)
    return None


def _try_number(value: Any) -> float | None:
    if isinstance(value, bool):
        return None
    if isinstance(value, (int, float)):
        return float(value)
    if isinstance(value, str):
        try:
            return float(value.strip())
        except ValueError:
            return None
    return None


def _resolve_model_value(model: Any, path: str | None):
    marker = _resolve_model_value.MARKER
    if model is None or not path:
        return marker
    current = model
    for segment in str(path).split("."):
        if current is None:
            return marker
        if isinstance(current, dict):
            if segment not in current:
                return marker
            current = current[segment]
        else:
            if not hasattr(current, segment):
                return marker
            current = getattr(current, segment)
    return current


_resolve_model_value.MARKER = object()


def _set_model_value(model: Any, path: str | None, value: Any) -> None:
    if model is None or not path:
        return
    segments = str(path).split(".")
    current = model
    for segment in segments[:-1]:
        if isinstance(current, dict):
            if segment not in current or not isinstance(current[segment], (dict, list)):
                current[segment] = {}
            current = current[segment]
        else:
            if not hasattr(current, segment):
                return
            current = getattr(current, segment)
    last = segments[-1]
    if isinstance(current, dict):
        current[last] = value
    else:
        try:
            setattr(current, last, value)
        except Exception:
            pass


def _read_field_value(field: QWidget | None):
    if field is None:
        return None
    checked_attr = getattr(field, "checked", None)
    if isinstance(checked_attr, bool):
        return checked_attr
    if hasattr(field, "value"):
        try:
            return field.value
        except Exception:
            pass
    if hasattr(field, "text"):
        try:
            return field.text
        except Exception:
            pass
    return None


def _write_field_value(field: QWidget | None, value) -> None:
    if field is None:
        return
    try:
        if isinstance(getattr(field, "checked", None), bool):
            field.checked = bool(value)
            return
        if hasattr(field, "value"):
            setattr(field, "value", value)
            return
        if hasattr(field, "text"):
            setattr(field, "text", value)
    except Exception:
        pass


def _fmt_number(value: float) -> str:
    if float(value).is_integer():
        return str(int(round(value)))
    return f"{value:g}"


def _evaluate_rule(rule: ElFormRule, value: Any, label: str, locale) -> str | None:
    if rule.required and _is_empty(value):
        return rule.message or locale.text("el.form.required", "{0}不能为空").format(label)
    if _is_empty(value):
        return None
    if rule.min_length is not None or rule.max_length is not None:
        length = _value_length(value)
        if length is None:
            return rule.message or locale.text("el.form.len", "{0}长度不合法").format(label)
        if rule.min_length is not None and length < rule.min_length:
            return rule.message or locale.text("el.form.minLen", "{0}长度不能少于 {1} 个字符").format(
                label, rule.min_length
            )
        if rule.max_length is not None and length > rule.max_length:
            return rule.message or locale.text("el.form.maxLen", "{0}长度不能超过 {1} 个字符").format(
                label, rule.max_length
            )
    if rule.pattern:
        text = value if isinstance(value, str) else str(value)
        if re.search(rule.pattern, text) is None:
            return rule.message or locale.text("el.form.pattern", "{0}格式不正确").format(label)
    if rule.min is not None or rule.max is not None:
        number = _try_number(value)
        if number is None:
            return rule.message or locale.text("el.form.number", "{0}必须是数字").format(label)
        if rule.min is not None and number < rule.min:
            return rule.message or locale.text("el.form.min", "{0}不能小于 {1}").format(label, _fmt_number(rule.min))
        if rule.max is not None and number > rule.max:
            return rule.message or locale.text("el.form.max", "{0}不能大于 {1}").format(label, _fmt_number(rule.max))
    if rule.validator is not None:
        result = rule.validator(value)
        if result is False:
            return rule.message or locale.text("el.form.pattern", "{0}格式不正确").format(label)
        if isinstance(result, str) and result:
            return result
    if rule.async_validator is not None:
        result = rule.async_validator(value)
        if inspect.isawaitable(result):
            try:
                result = asyncio.run(result)
            except RuntimeError:
                loop = asyncio.new_event_loop()
                try:
                    result = loop.run_until_complete(result)
                finally:
                    loop.close()
        if result is False:
            return rule.message or locale.text("el.form.pattern", "{0}格式不正确").format(label)
        if isinstance(result, str) and result:
            return result
    return None


class ElForm(ElWidget):
    """表单容器（对应 ``ElForm`` / WPF ``ElForm``）。"""

    submitted = ElSignal()

    def __init__(
        self,
        model=None,
        *,
        rules: dict | None = None,
        label_width: float | None = None,
        label_position: ElFormLabelPosition | str = ElFormLabelPosition.RIGHT,
        label_suffix: str = "",
        hide_required_asterisk: bool = False,
        show_message: bool = True,
        validate_on_rule_change: bool = False,
        disabled: bool = False,
        inline: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._model = model
        self._rules: dict[str, list[ElFormRule]] = {}
        self._items: list["ElFormItem"] = []
        self._label_width = None if label_width is None else float(label_width)
        self._label_position = coerce_enum(label_position, ElFormLabelPosition)
        self._label_suffix = str(label_suffix or "")
        self._hide_required_asterisk = bool(hide_required_asterisk)
        self._show_message = bool(show_message)
        self._validate_on_rule_change = bool(validate_on_rule_change)
        self._inline = bool(inline)
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(0, 0, 0, 0)
        self._layout.setSpacing(0)
        if rules:
            self.set_rules(rules)
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Preferred)
        self.setEnabled(not disabled)

    # -- 属性 -------------------------------------------------------------
    @property
    def model(self):
        return self._model

    @model.setter
    def model(self, value) -> None:
        self._model = value

    @property
    def rules(self) -> dict[str, list[ElFormRule]]:
        return self._rules

    def set_rules(self, prop_or_rules, rules: list | None = None) -> None:
        """设置规则：``set_rules({"name": [...]})`` 或 ``set_rules("name", [...])``。"""
        if isinstance(prop_or_rules, dict):
            items = {str(k): [ElFormRule.coerce(r) for r in v] for k, v in prop_or_rules.items()}
        else:
            items = {str(prop_or_rules): [ElFormRule.coerce(r) for r in (rules or [])]}
        for prop, rule_list in items.items():
            self._rules[prop] = rule_list
        self._notify_rule_changed()

    def set_field_rules(self, prop: str, rules: list) -> None:
        """替换指定字段的规则列表。"""
        self._rules[str(prop)] = [ElFormRule.coerce(r) for r in rules]
        self._notify_rule_changed()

    def get_rules(self, prop: str | None) -> list[ElFormRule]:
        if not prop:
            return []
        return list(self._rules.get(str(prop), []))

    def _notify_rule_changed(self) -> None:
        for item in self._items:
            item._sync_from_form()
            if self._validate_on_rule_change and item.validate_state not in (ElValidationState.NONE,):
                item.validate(ElFormTrigger.SUBMIT)

    @property
    def label_width(self):
        return self._label_width

    @label_width.setter
    def label_width(self, value) -> None:
        self._label_width = None if value is None else float(value)
        self._sync_items()

    @property
    def label_position(self) -> ElFormLabelPosition:
        return self._label_position

    @label_position.setter
    def label_position(self, value) -> None:
        self._label_position = coerce_enum(value, ElFormLabelPosition)
        self._sync_items()

    @property
    def label_suffix(self) -> str:
        return self._label_suffix

    @label_suffix.setter
    def label_suffix(self, value: str) -> None:
        self._label_suffix = str(value or "")
        self._sync_items()

    @property
    def hide_required_asterisk(self) -> bool:
        return self._hide_required_asterisk

    @hide_required_asterisk.setter
    def hide_required_asterisk(self, value: bool) -> None:
        self._hide_required_asterisk = bool(value)
        self._sync_items()

    @property
    def show_message(self) -> bool:
        return self._show_message

    @show_message.setter
    def show_message(self, value: bool) -> None:
        self._show_message = bool(value)
        self._sync_items()

    @property
    def inline(self) -> bool:
        return self._inline

    @inline.setter
    def inline(self, value: bool) -> None:
        self._inline = bool(value)
        self._refresh()

    @property
    def disabled(self) -> bool:
        return not self.isEnabled()

    @disabled.setter
    def disabled(self, value: bool) -> None:
        self.setEnabled(not bool(value))

    @property
    def items(self) -> list["ElFormItem"]:
        return list(self._items)

    # -- 表单项管理 -------------------------------------------------------
    def add_item(self, item: "ElFormItem") -> "ElFormItem":
        """添加已构造的表单项。"""
        if item not in self._items:
            self._items.append(item)
            self._layout.addWidget(item)
            item._form = self
            item._sync_from_form()
        return item

    def add_field(
        self,
        prop: str | None,
        label: str | None,
        field_widget: QWidget,
        *,
        rules: list | None = None,
        required: bool = False,
    ) -> "ElFormItem":
        """便捷方法：创建并添加一个表单项。"""
        item = ElFormItem(prop, label, field_widget, rules=rules, required=required)
        return self.add_item(item)

    def add(self, item: QWidget) -> QWidget:
        if isinstance(item, ElFormItem):
            self.add_item(item)
        else:
            self._layout.addWidget(item)
        return item

    def _sync_items(self) -> None:
        for item in self._items:
            item._sync_from_form()

    # -- 校验 -------------------------------------------------------------
    def validate(self, trigger: ElFormTrigger | str = ElFormTrigger.SUBMIT) -> ElFormValidateResult:
        """校验全部表单项，返回整体结果。"""
        trigger = _coerce_trigger(trigger)
        errors: dict[str, str] = {}
        valid = True
        for index, item in enumerate(self._items):
            key = item.prop or f"field{index}"
            item_ok = item.validate(trigger)
            if not item_ok:
                valid = False
                if item.error:
                    errors[item.prop or key] = item.error
        return ElFormValidateResult(valid, errors)

    def validate_field(self, prop: str, trigger: ElFormTrigger | str = ElFormTrigger.SUBMIT) -> bool:
        """校验指定字段（按 ``prop`` 匹配）。"""
        trigger = _coerce_trigger(trigger)
        for item in self._items:
            if item.prop == prop:
                return item.validate(trigger)
        return True

    def clear_validate(self) -> None:
        """清除全部表单项的校验状态与错误文案。"""
        for item in self._items:
            item.clear_validate()

    def reset_fields(self) -> None:
        """把全部表单项恢复为初始值并清除校验状态。"""
        for item in self._items:
            item.reset_field()

    def submit(self) -> ElFormValidateResult:
        """提交表单：校验并通过 ``submitted`` 信号广播结果。"""
        result = self.validate(ElFormTrigger.SUBMIT)
        self.submitted.emit(result)
        return result

    def paint_content(self, painter: QPainter) -> None:
        pass


class ElFormItem(ElWidget):
    """表单项（对应 ``ElFormItem`` / WPF ``ElFormItem``）：标签、控件与校验信息。"""

    def __init__(
        self,
        prop: str | None = None,
        label: str | None = None,
        field_widget: QWidget | None = None,
        *,
        rules: list | None = None,
        required: bool = False,
        label_width: float | None = None,
        label_position: ElFormLabelPosition | str | None = None,
        show_message: bool | None = None,
        inline_message: bool = False,
        parent=None,
    ) -> None:
        super().__init__(parent)
        self._prop = prop
        self._label = label
        self._field: QWidget | None = None
        self._rules: list[ElFormRule] = [ElFormRule.coerce(r) for r in (rules or [])]
        self._required = bool(required)
        self._label_width = None if label_width is None else float(label_width)
        self._label_position = (
            None if label_position is None else coerce_enum(label_position, ElFormLabelPosition)
        )
        self._show_message_override = show_message
        self._inline_message = bool(inline_message)
        self._form: ElForm | None = None
        self._error: str | None = None
        self._state = ElValidationState.NONE
        self._initial_value = _resolve_model_value.MARKER
        self._initial_checked = _resolve_model_value.MARKER
        self._field_layout_rect = QRectF()
        self._connecting = False
        self.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        if field_widget is not None:
            self._bind_field(field_widget)

    # -- 属性 -------------------------------------------------------------
    @property
    def prop(self) -> str | None:
        return self._prop

    @prop.setter
    def prop(self, value: str | None) -> None:
        self._prop = value
        self._sync_from_form()
        self._refresh()

    @property
    def label(self) -> str | None:
        return self._label

    @label.setter
    def label(self, value: str | None) -> None:
        self._label = value
        self._refresh()

    @property
    def field(self) -> QWidget | None:
        return self._field

    @field.setter
    def field(self, widget: QWidget | None) -> None:
        self._bind_field(widget)

    @property
    def rules(self) -> list[ElFormRule]:
        return self._rules

    @rules.setter
    def rules(self, value: list) -> None:
        self._rules = [ElFormRule.coerce(r) for r in (value or [])]
        self._sync_from_form()
        self._refresh()

    @property
    def required(self) -> bool:
        """是否强制显示必填星号（与 WPF 一致：仅影响星号显示，校验仍由 rules 决定）。"""
        return self._required

    @required.setter
    def required(self, value: bool) -> None:
        self._required = bool(value)
        self._refresh()

    @property
    def label_width(self):
        return self._label_width

    @label_width.setter
    def label_width(self, value) -> None:
        self._label_width = None if value is None else float(value)
        self._refresh()

    @property
    def label_position(self):
        return self._label_position

    @label_position.setter
    def label_position(self, value) -> None:
        self._label_position = None if value is None else coerce_enum(value, ElFormLabelPosition)
        self._refresh()

    @property
    def show_message(self) -> bool:
        if self._show_message_override is not None:
            return bool(self._show_message_override)
        if self._form is not None:
            return self._form.show_message
        return True

    @show_message.setter
    def show_message(self, value) -> None:
        self._show_message_override = None if value is None else bool(value)
        self._refresh()

    @property
    def error(self) -> str | None:
        return self._error

    @property
    def has_error(self) -> bool:
        return self._error is not None and self._error != ""

    @property
    def validate_state(self) -> ElValidationState:
        return self._state

    @property
    def is_required(self) -> bool:
        """是否显示必填星号：``required`` 为真或任一规则要求必填。"""
        return self._required or any(rule.required for rule in self._all_rules())

    @property
    def value(self):
        return self._resolve_value()

    @value.setter
    def value(self, val) -> None:
        self._write_value(val)

    # -- 绑定 -------------------------------------------------------------
    def _bind_field(self, widget: QWidget | None) -> None:
        if self._field is widget:
            return
        if self._field is not None:
            self._field.setParent(None)
        self._field = widget
        if widget is None:
            return
        widget.setParent(self)
        widget.show()
        self._capture_initial_value()
        if hasattr(widget, "focus_changed"):
            try:
                widget.focus_changed.connect(self._on_field_focus_changed)
            except Exception:
                pass
        if hasattr(widget, "changed"):
            try:
                widget.changed.connect(self._on_field_changed)
            except Exception:
                pass
        self._refresh()

    def _capture_initial_value(self) -> None:
        if self._field is None:
            return
        checked = getattr(self._field, "checked", None)
        if isinstance(checked, bool):
            self._initial_checked = checked
        try:
            self._initial_value = _read_field_value(self._field)
        except Exception:
            self._initial_value = None

    def _all_rules(self) -> list[ElFormRule]:
        rules = list(self._rules)
        if self._form is not None:
            rules.extend(self._form.get_rules(self._prop))
        return rules

    def _resolve_value(self):
        if self._form is not None and self._form.model is not None and self._prop:
            resolved = _resolve_model_value(self._form.model, self._prop)
            if resolved is not _resolve_model_value.MARKER:
                return resolved
        return _read_field_value(self._field)

    def _write_value(self, val) -> None:
        if self._form is not None and self._form.model is not None and self._prop:
            resolved = _resolve_model_value(self._form.model, self._prop)
            if resolved is not _resolve_model_value.MARKER:
                _set_model_value(self._form.model, self._prop, val)
        _write_field_value(self._field, val)

    # -- 校验 -------------------------------------------------------------
    def _on_field_changed(self, *_args) -> None:
        if self._connecting:
            return
        if self._form is not None and self._form.model is not None and self._prop:
            resolved = _resolve_model_value(self._form.model, self._prop)
            if resolved is not _resolve_model_value.MARKER and self._field is not None:
                _set_model_value(self._form.model, self._prop, _read_field_value(self._field))
        self.validate(ElFormTrigger.CHANGE)

    def _on_field_focus_changed(self, focused: bool, *_args) -> None:
        if not focused:
            self.validate(ElFormTrigger.BLUR)

    def validate(self, trigger: ElFormTrigger | str = ElFormTrigger.SUBMIT) -> bool:
        """按触发时机校验本项，更新错误文案与状态，返回是否通过。"""
        trigger = _coerce_trigger(trigger)
        rules = self._all_rules()
        if trigger == ElFormTrigger.SUBMIT:
            applicable = rules
        else:
            applicable = [r for r in rules if r.trigger in (ElFormTrigger.ALL, trigger)]
        if not applicable:
            if trigger == ElFormTrigger.SUBMIT:
                self.clear_validate()
            return True
        value = self._resolve_value()
        label = self._label if self._label else (self._prop or "")
        error: str | None = None
        for rule in applicable:
            error = _evaluate_rule(rule, value, label, self.locale())
            if error:
                break
        if error:
            self._set_error(error)
            self._set_state(ElValidationState.ERROR)
            return False
        self._set_error(None)
        self._set_state(ElValidationState.SUCCESS)
        return True

    def clear_validate(self) -> None:
        self._set_error(None)
        self._set_state(ElValidationState.NONE)

    def reset_field(self) -> None:
        """恢复控件初始值并清除校验状态。"""
        if self._field is not None and self._initial_value is not _resolve_model_value.MARKER:
            self._connecting = True
            try:
                if self._initial_checked is not _resolve_model_value.MARKER:
                    self._write_value(self._initial_checked)
                else:
                    self._write_value(self._initial_value)
            finally:
                self._connecting = False
        self.clear_validate()

    def _set_error(self, error: str | None) -> None:
        if error == self._error:
            return
        self._error = error
        self._propagate_invalid()
        self.updateGeometry()
        self._refresh()

    def _set_state(self, state: ElValidationState) -> None:
        if state == self._state:
            return
        self._state = state
        if state in (ElValidationState.ERROR,):
            self._propagate_invalid()
        self.update()

    def _propagate_invalid(self) -> None:
        if self._field is None:
            return
        invalid = self.has_error
        for target in (self._field,):
            if hasattr(target, "set_invalid"):
                try:
                    target.set_invalid(invalid)
                except Exception:
                    pass
            elif hasattr(target, "_elqt_invalid"):
                target._elqt_invalid = invalid
                target.update()

    def _sync_from_form(self) -> None:
        self._refresh()

    # -- 布局 -------------------------------------------------------------
    def _effective_label(self) -> str:
        label = self._label or ""
        suffix = self._form.label_suffix if self._form is not None else ""
        return f"{label}{suffix}" if label else ""

    def _effective_position(self) -> ElFormLabelPosition:
        if self._label_position is not None:
            return self._label_position
        if self._form is not None:
            return self._form.label_position
        return ElFormLabelPosition.RIGHT

    def _effective_label_width(self) -> float | None:
        if self._label_width is not None:
            return self._label_width
        if self._form is not None and self._form.label_width is not None:
            return self._form.label_width
        return None

    def _label_font(self):
        weight = int(self.token("ElFormLabelFontWeight"))
        return self.make_font("ElFormLabelFontSize", weight)

    def _error_font(self):
        return self.make_font("ElFormItemErrorFontSize", 400)

    def _show_error(self) -> bool:
        return self.has_error and self.show_message

    def _compute_layout(self, width: float | None = None) -> dict:
        width = float(self.width() if width is None else width)
        if width <= 0:
            width = 480.0
        label_font = self._label_font()
        label_metrics = QFontMetricsF(label_font)
        error_font = self._error_font()
        error_metrics = QFontMetricsF(error_font)
        label = self._effective_label()
        position = self._effective_position()
        label_width_override = self._effective_label_width()
        required_gap = float(self.token("ElFormItemRequiredGap")[2]) if self.is_required else 0.0
        show_asterisk = self.is_required and not (
            self._form.hide_required_asterisk if self._form is not None else False
        )
        label_text_w = label_metrics.horizontalAdvance(label) if label else 0.0
        label_w = label_width_override if label_width_override is not None else (
            label_text_w + (required_gap + label_metrics.horizontalAdvance("*") if show_asterisk else 0.0) + 1.0
        )
        field = self._field
        if field is not None:
            field_hint = field.sizeHint()
            field_h = max(1.0, float(field_hint.height()))
            field_pref_w = float(field_hint.width())
        else:
            field_h = 0.0
            field_pref_w = 0.0
        label_margin = self.token("ElFormItemLabelMargin")
        top_margin = self.token("ElFormItemTopLabelMargin")
        error_margin = self.token("ElFormItemErrorMargin")
        item_margin = self.token("ElFormItemMargin")
        error_h = error_metrics.height() if self._show_error() else 0.0
        error_gap = error_margin[1] if error_h else 0.0
        label_row_h = label_metrics.height() if label else 0.0
        layout = {
            "width": width,
            "label": label,
            "position": position,
            "label_font": label_font,
            "label_metrics": label_metrics,
            "error_font": error_font,
            "error_metrics": error_metrics,
            "show_asterisk": show_asterisk,
            "required_gap": required_gap,
            "label_text_w": label_text_w,
            "label_w": label_w,
            "label_margin": label_margin,
            "top_margin": top_margin,
            "error_margin": error_margin,
            "item_margin": item_margin,
            "error_h": error_h,
            "error_gap": error_gap,
            "label_row_h": label_row_h,
            "field_h": field_h,
            "field_pref_w": field_pref_w,
        }
        if position == ElFormLabelPosition.TOP:
            label_rect = QRectF(0.0, 0.0, width, label_row_h)
            field_top = label_row_h + (top_margin[3] if label else 0.0)
            field_left = 0.0
            field_w = width
            content_h = field_top + field_h
        elif position == ElFormLabelPosition.LEFT:
            label_rect = QRectF(0.0, 0.0, label_w, max(label_row_h, field_h))
            field_left = label_w + label_margin[2]
            field_top = max(0.0, (max(label_row_h, field_h) - field_h) / 2.0 if field_h < label_row_h else 0.0)
            field_w = max(0.0, width - field_left)
            content_h = max(label_row_h, field_h)
        else:  # RIGHT
            label_h = max(label_row_h, field_h)
            label_rect = QRectF(0.0, 0.0, label_w, label_h)
            field_left = label_w + label_margin[2]
            field_top = max(0.0, (label_h - field_h) / 2.0)
            field_w = max(0.0, width - field_left)
            content_h = label_h
        error_rect = QRectF(field_left, content_h + error_gap, max(0.0, width - field_left), error_h)
        total_h = content_h + (error_gap + error_h if error_h else 0.0) + item_margin[3]
        layout.update(
            {
                "label_rect": label_rect,
                "field_rect": QRectF(field_left, field_top, field_w, field_h),
                "field_left": field_left,
                "field_top": field_top,
                "field_w": field_w,
                "content_h": content_h,
                "error_rect": error_rect,
                "total_h": total_h,
            }
        )
        return layout

    def _apply_field_geometry(self, layout: dict) -> None:
        if self._field is None:
            return
        rect = layout["field_rect"]
        self._field.setGeometry(
            int(round(rect.left())),
            int(round(rect.top())),
            max(1, int(round(rect.width()))),
            max(1, int(round(rect.height()))),
        )

    def sizeHint(self) -> QSize:  # noqa: N802
        layout = self._compute_layout(self.width() if self.width() > 0 else 480.0)
        position = layout["position"]
        if position == ElFormLabelPosition.TOP:
            width = max(layout["field_pref_w"], layout["label_text_w"])
        else:
            width = layout["field_left"] + layout["field_pref_w"]
        return QSize(int(round(width)), int(round(layout["total_h"])))

    def minimumSizeHint(self) -> QSize:  # noqa: N802
        layout = self._compute_layout(self.width() if self.width() > 0 else 480.0)
        height = int(round(layout["total_h"]))
        if layout["position"] == ElFormLabelPosition.TOP:
            width = 60
        else:
            width = int(round(layout["field_left"] + 40))
        return QSize(width, height)

    def resizeEvent(self, event) -> None:  # noqa: N802
        super().resizeEvent(event)
        layout = self._compute_layout(self.width())
        self._apply_field_geometry(layout)

    def _refresh(self) -> None:
        layout = self._compute_layout(self.width() if self.width() > 0 else 480.0)
        self._apply_field_geometry(layout)
        super()._refresh()

    def showEvent(self, event) -> None:  # noqa: N802
        super().showEvent(event)
        layout = self._compute_layout(self.width())
        self._apply_field_geometry(layout)

    # -- 绘制 -------------------------------------------------------------
    def paint_content(self, painter: QPainter) -> None:
        layout = self._compute_layout(self.width())
        self._apply_field_geometry(layout)
        font = layout["label_font"]
        color = self.color("TextRegular")
        label_rect = layout["label_rect"]
        label = layout["label"]
        position = layout["position"]
        align = (
            Qt.AlignmentFlag.AlignLeft
            if position == ElFormLabelPosition.LEFT
            else (
                Qt.AlignmentFlag.AlignLeft
                if position == ElFormLabelPosition.TOP
                else Qt.AlignmentFlag.AlignRight
            )
        )
        x = label_rect.left()
        text_right = label_rect.right()
        if layout["show_asterisk"]:
            star_w = layout["label_metrics"].horizontalAdvance("*")
            if position == ElFormLabelPosition.RIGHT:
                draw_text(
                    painter,
                    QRectF(text_right - star_w - 1.0, label_rect.top(), star_w + 1.0, label_rect.height()),
                    "*",
                    font,
                    self.color("Danger"),
                    align=Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter,
                )
                text_right -= star_w + layout["required_gap"]
            else:
                draw_text(
                    painter,
                    QRectF(x, label_rect.top(), star_w + 1.0, label_rect.height()),
                    "*",
                    font,
                    self.color("Danger"),
                    align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                )
                x += star_w + layout["required_gap"]
        if label:
            draw_text(
                painter,
                QRectF(x, label_rect.top(), max(0.0, text_right - x), label_rect.height()),
                label,
                font,
                color,
                align=align | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
        if self._show_error():
            error_rect = layout["error_rect"]
            icon_size = layout["error_font"].pixelSize()
            icon_rect = QRectF(error_rect.left(), error_rect.center().y() - icon_size / 2.0, icon_size, icon_size)
            ElIcons.paint(painter, icon_rect, "circle-close-filled", self.color("Danger"))
            draw_text(
                painter,
                QRectF(
                    icon_rect.right() + 4.0,
                    error_rect.top(),
                    max(0.0, error_rect.width() - icon_size - 4.0),
                    error_rect.height(),
                ),
                self._error or "",
                layout["error_font"],
                self.color("Danger"),
                align=Qt.AlignmentFlag.AlignLeft | Qt.AlignmentFlag.AlignVCenter,
                elide=True,
            )
