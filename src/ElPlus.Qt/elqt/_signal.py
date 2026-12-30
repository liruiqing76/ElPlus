"""轻量事件信号：支持弱引用绑定方法，避免主题引擎 / 父控件持有子控件导致泄漏。"""

from __future__ import annotations

import inspect
import weakref
from typing import Any, Callable


class ElSignal:
    """极简回调列表，接口与 Qt Signal 的 ``connect`` / ``disconnect`` / ``emit`` 对齐。"""

    __slots__ = ("_listeners",)

    def __init__(self) -> None:
        self._listeners: list[Any] = []

    @staticmethod
    def _resolve(ref: Any):
        if isinstance(ref, weakref.WeakMethod):
            return ref()
        return ref

    def connect(self, callback: Callable) -> None:
        if callback is None:
            raise TypeError("connect 需要可调用对象。")
        if any(self._resolve(item) == callback for item in self._listeners):
            return
        if inspect.ismethod(callback):
            self._listeners.append(weakref.WeakMethod(callback))
        else:
            self._listeners.append(callback)

    def disconnect(self, callback: Callable | None = None) -> None:
        if callback is None:
            self._listeners.clear()
            return
        self._listeners = [
            item for item in self._listeners if self._resolve(item) != callback
        ]

    @staticmethod
    def _qt_alive(callback) -> bool:
        """绑定的 Qt 对象已从 C++ 侧销毁时返回 False。"""
        owner = getattr(callback, "__self__", None)
        if owner is None or not hasattr(owner, "metaObject"):
            return True
        try:
            import shiboken6

            return bool(shiboken6.isValid(owner))
        except Exception:
            return True

    def emit(self, *args: Any) -> None:
        dead: list[Any] = []
        for item in list(self._listeners):
            callback = self._resolve(item)
            if callback is None:
                dead.append(item)
                continue
            if not self._qt_alive(callback):
                dead.append(item)
                continue
            try:
                callback(*args)
            except RuntimeError:
                # 监听者底层 C++ 对象已销毁（如已关闭的窗口子控件），清理该监听
                dead.append(item)
        if dead:
            self._listeners = [item for item in self._listeners if item not in dead]

    def __len__(self) -> int:
        return sum(1 for item in self._listeners if self._resolve(item) is not None)
