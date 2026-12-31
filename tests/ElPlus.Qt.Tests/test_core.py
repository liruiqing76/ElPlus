"""ElQT 核心测试：令牌、主题、调色板、图标、语言包、尺寸与浮层定位。"""

from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

import _bootstrap as boot

boot.get_app()

from PySide6.QtCore import QRect, QSize, Qt
from PySide6.QtGui import QImage

from elqt import (
    ElBuiltInThemes,
    ElColor,
    ElConfig,
    ElConfigScope,
    ElIcons,
    ElLocale,
    ElSize,
    ElSizeScope,
    ElTheme,
    ElThemeError,
    ElThemeMode,
    ElTokenError,
    ElTokenKeys,
    ElTokenPalette,
    ThemeSpec,
    resolve_theme,
)
from elqt.overlay_position import compute_position, parse_placement
from elqt.tokens import DEFAULTS, PRIMITIVES, TOKEN_KINDS, resolve_tokens


class ElColorTests(unittest.TestCase):
    def test_hex_round_trip(self):
        c = ElColor.from_hex("#409EFF")
        self.assertEqual((c.a, c.r, c.g, c.b), (255, 0x40, 0x9E, 0xFF))
        self.assertEqual(c.to_hex().upper(), "#409EFF")
        self.assertEqual(c.to_hex(include_alpha=True).upper(), "#FF409EFF")
        self.assertEqual(ElColor.coerce(c), c)
        with self.assertRaises(ValueError):
            ElColor.from_hex("#12")

    def test_mix_half_up(self):
        a = ElColor.from_hex("#000000")
        b = ElColor.from_hex("#FFFFFF")
        mixed = ElColor.mix(a, b, 0.5)
        self.assertEqual(mixed.r, 128)
        self.assertEqual(mixed.with_alpha(128).a, 128)


class TokenTests(unittest.TestCase):
    def test_defaults_and_kinds(self):
        self.assertIn("ElControlHeightDefault", PRIMITIVES)
        self.assertEqual(DEFAULTS[ElTokenKeys.ControlHeightDefault], 32.0)
        self.assertEqual(TOKEN_KINDS["ElButtonHeightDefault"], "number")
        self.assertEqual(TOKEN_KINDS["ElButtonPaddingDefault"], "thickness")
        self.assertIn("ElCardShadow", DEFAULTS)

    def test_resolve_overrides_and_alias_chain(self):
        resolved = resolve_tokens({ElTokenKeys.CornerRadiusBase: 8.0, "ElButtonRadius": 8.0})
        self.assertEqual(resolved["ElButtonRadius"], 8.0)
        self.assertEqual(resolved["ElButtonHeightDefault"], 32.0)
        # 别名展开：ElInputFontSizeDefault 指向 ElFontSizeBase
        self.assertEqual(resolved["ElInputFontSizeDefault"], 14.0)

    def test_unknown_key_rejected(self):
        with self.assertRaises(ElTokenError):
            resolve_tokens({"ElNotARealToken": 1})

    def test_wrong_type_rejected(self):
        with self.assertRaises(ElTokenError):
            resolve_tokens({ElTokenKeys.CornerRadiusBase: "not-a-number"})
        with self.assertRaises(ElTokenError):
            resolve_tokens({"ElButtonPaddingDefault": {"bad": 1}})
        with self.assertRaises(ElTokenError):
            resolve_tokens({ElTokenKeys.CornerRadiusBase: True})

    def test_alias_cycle_rejected(self):
        with self.assertRaises(ElTokenError):
            resolve_tokens({"ElButtonRadius": "ElButtonRadius"})


class ThemeTests(unittest.TestCase):
    def tearDown(self):
        boot.reset_app_state()

    def test_all_builtin_themes_resolve(self):
        themes = ElBuiltInThemes.all()
        self.assertEqual(
            {t.name for t in themes},
            {"Light", "Dark", "Compact", "Rounded", "HighContrast", "Ocean", "Violet", "Fluent", "Midnight", "Material", "Carbon", "Nord", "Catppuccin"},
        )
        for spec in themes:
            resolved = resolve_theme(spec)
            self.assertIn("ElButtonHeightDefault", resolved.tokens)
            self.assertIsNotNone(resolved.palette["Primary"])

    def test_apply_midnight_theme(self):
        ElTheme.apply("Midnight")
        self.assertEqual(ElTheme.mode(), ElThemeMode.DARK)
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#6C8CFF")
        self.assertEqual(ElTheme.color("BgPage").to_hex().upper(), "#0A0F1F")
        self.assertEqual(ElTheme.token("ElControlHeightDefault"), 34)
        self.assertEqual(ElTheme.token("ElCornerRadiusLarge"), 12)

        ElTheme.apply("Material")
        self.assertEqual(ElTheme.mode(), ElThemeMode.LIGHT)
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#6750A4")
        self.assertEqual(ElTheme.color("Success").to_hex().upper(), "#146C2E")
        self.assertEqual(ElTheme.color("BgPage").to_hex().upper(), "#F3EDF7")
        self.assertEqual(ElTheme.token("ElControlHeightDefault"), 40)
        self.assertEqual(ElTheme.token("ElCornerRadiusLarge"), 16)

        ElTheme.apply("Carbon")
        self.assertEqual(ElTheme.mode(), ElThemeMode.LIGHT)
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#0F62FE")
        self.assertEqual(ElTheme.color("BgPage").to_hex().upper(), "#F4F4F4")
        self.assertEqual(ElTheme.token("ElCornerRadiusBase"), 2)

        ElTheme.apply("Nord")
        self.assertEqual(ElTheme.mode(), ElThemeMode.DARK)
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#5E81AC")
        self.assertEqual(ElTheme.color("BgBase").to_hex().upper(), "#3B4252")
        self.assertEqual(ElTheme.token("ElControlHeightDefault"), 34)

        ElTheme.apply("Catppuccin")
        self.assertEqual(ElTheme.mode(), ElThemeMode.DARK)
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#7287FD")
        self.assertEqual(ElTheme.color("Success").to_hex().upper(), "#40A02B")
        self.assertEqual(ElTheme.color("BgPage").to_hex().upper(), "#181825")
        self.assertEqual(ElTheme.token("ElControlHeightDefault"), 36)
        self.assertEqual(ElTheme.token("ElCornerRadiusLarge"), 14)

    def test_apply_dark_theme_changes_palette(self):
        ElTheme.apply("Light")
        light_bg = ElTheme.color("BgBase")
        ElTheme.apply_theme("Dark")
        self.assertEqual(ElTheme.mode(), ElThemeMode.DARK)
        self.assertNotEqual(ElTheme.color("BgBase"), light_bg)
        self.assertEqual(ElTheme.current_theme().name, "Dark")

    def test_set_primary_and_token(self):
        ElTheme.apply("Light")
        ElTheme.set_primary_color("#722ED1")
        self.assertEqual(ElTheme.primary_color().to_hex().upper(), "#722ED1")
        ElTheme.set_token(ElTokenKeys.CornerRadiusBase, 10.0)
        self.assertEqual(ElTheme.token("ElButtonRadius"), 10.0)
        ElTheme.clear_token(ElTokenKeys.CornerRadiusBase)
        self.assertEqual(ElTheme.token("ElButtonRadius"), 4.0)

    def test_failed_apply_is_atomic(self):
        ElTheme.apply("Light")
        before = ElTheme.current_theme()
        bad = ThemeSpec.create("Bad", "Light", "#409EFF").with_token("ElUnknownToken", 1)
        with self.assertRaises(ElThemeError):
            ElTheme.apply_theme(bad)
        self.assertIs(ElTheme.current_theme(), before)
        with self.assertRaises(ElThemeError):
            ElTheme.apply_theme(ThemeSpec.create("BadType", "Light", "#409EFF").with_token("ElButtonRadius", "x"))
        self.assertIs(ElTheme.current_theme(), before)

    def test_serialize_round_trip_and_save(self):
        spec = ThemeSpec.create("Brand", "Dark", "#722ED1").with_token(ElTokenKeys.CornerRadiusBase, 6.0)
        data = ElTheme.serialize(spec)
        loaded = ElTheme.deserialize(data)
        self.assertEqual(loaded.name, "Brand")
        self.assertEqual(loaded.mode, "Dark")
        self.assertEqual(loaded.token_overrides[ElTokenKeys.CornerRadiusBase], 6.0)
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "brand.json"
            ElTheme.save_theme(path, spec)
            again = ElTheme.load_theme(path)
            self.assertEqual(again.name, "Brand")
            self.assertEqual(again.primary_color.to_hex().upper(), "#722ED1")

    def test_toggle_mode(self):
        ElTheme.apply("Light")
        mode = ElTheme.toggle()
        self.assertEqual(mode, ElThemeMode.DARK)
        self.assertEqual(ElTheme.mode(), ElThemeMode.DARK)

    def test_palette_contains_type_scales(self):
        palette = ElTokenPalette.create("Light", "#409EFF", "#67C23A", "#E6A23C", "#F56C6C", "#909399")
        from elqt.color import ElColor as C

        self.assertEqual(palette["Primary"], C.from_hex("#409EFF"))
        self.assertIn("PrimaryLight9", palette.colors)
        self.assertIn("DangerDark2", palette.colors)


class ConfigLocaleTests(unittest.TestCase):
    def tearDown(self):
        boot.reset_app_state()

    def test_size_scope_inheritance(self):
        from PySide6.QtWidgets import QWidget

        outer = QWidget()
        inner = QWidget(outer)
        self.assertEqual(ElSizeScope.get_size(inner), ElSize.DEFAULT)
        ElSizeScope.set_size(outer, "Small")
        self.assertEqual(ElSizeScope.get_size(inner), ElSize.SMALL)
        ElConfig.default_size = ElSize.LARGE
        self.assertEqual(ElSizeScope.get_size(QWidget()), ElSize.LARGE)
        ElConfig.reset()

    def test_locale_lookup_and_prefix(self):
        self.assertEqual(len(ElLocale.names()), 8)
        zh = ElLocale.from_name("zh-CN")
        self.assertEqual(zh.text("el.common.confirm"), "确定")
        self.assertEqual(zh.format("el.pagination.total", 12), "共 12 条")
        self.assertEqual(ElLocale.from_name("en").name, "en-US")
        self.assertEqual(ElLocale.from_name("zh-HK").name, "zh-TW")
        self.assertEqual(ElLocale.from_name(None).name, "zh-CN")
        self.assertEqual(ElLocale.from_name("xx-YY").name, "zh-CN")

    def test_config_scope_locale(self):
        from PySide6.QtWidgets import QWidget

        parent = QWidget()
        child = QWidget(parent)
        ElConfigScope.set_locale(parent, "en-US")
        from elqt.config import ElConfigScope as Scope

        self.assertEqual(Scope.resolve_locale_name(child), "en-US")
        ElConfigScope.set_locale(parent, None)
        self.assertEqual(Scope.resolve_locale_name(child), "zh-CN")


class IconTests(unittest.TestCase):
    def test_icon_registry_and_render(self):
        self.assertGreaterEqual(len(ElIcons.names()), 293)
        self.assertEqual(ElIcons.Search, "search")
        self.assertTrue(ElIcons.has("arrow-down"))
        self.assertFalse(ElIcons.has("not-a-real-icon"))
        pix = ElIcons.render_pixmap("search", ElColor.from_hex("#409EFF"), 20)
        self.assertEqual((pix.width(), pix.height()), (20, 20))
        image = pix.toImage()
        self.assertEqual(image.format(), QImage.Format.Format_ARGB32_Premultiplied)
        # 非空图标应至少有一个不透明像素
        opaque = any(
            image.pixelColor(x, y).alpha() > 0
            for x in range(0, 20, 2)
            for y in range(0, 20, 2)
        )
        self.assertTrue(opaque)


class OverlayPositionTests(unittest.TestCase):
    def test_parse_placement_variants(self):
        self.assertEqual(parse_placement("BottomStart").value, "BottomStart")
        self.assertEqual(parse_placement("bottom-start").value, "BottomStart")
        self.assertEqual(parse_placement("top_end").value, "TopEnd")
        with self.assertRaises(ValueError):
            parse_placement("diagonal")

    def test_basic_placements(self):
        anchor = QRect(100, 100, 80, 32)
        size = QSize(120, 60)
        x, y, p = compute_position(anchor, size, "Bottom", 8, QRect(0, 0, 1000, 1000))
        self.assertEqual((x, y, p), (80, 140, "Bottom"))
        x, y, p = compute_position(anchor, size, "TopStart", 4, QRect(0, 0, 1000, 1000))
        self.assertEqual((x, y, p), (100, 36, "TopStart"))
        x, y, p = compute_position(anchor, size, "Right", 0, QRect(0, 0, 1000, 1000))
        self.assertEqual((x, y, p), (180, 86, "Right"))

    def test_flip_and_clamp(self):
        viewport = QRect(0, 0, 500, 300)
        anchor = QRect(200, 260, 60, 30)
        x, y, p = compute_position(anchor, (100, 60), "Bottom", 4, viewport)
        self.assertEqual(p, "Top")
        self.assertLess(y, anchor.y())
        anchor = QRect(460, 100, 30, 30)
        x, y, p = compute_position(anchor, (100, 60), "Right", 2, viewport)
        self.assertEqual(p, "Left")
        # 视口收敛留 8px 边距
        x, y, p = compute_position(QRect(0, 0, 10, 10), (100, 60), "TopStart", 0, viewport)
        self.assertGreaterEqual(x, 0)
        self.assertGreaterEqual(y, 0)

    def test_viewport_placements(self):
        vp = QRect(0, 0, 800, 600)
        x, y, p = compute_position((0, 0, 0, 0), (200, 100), "ViewportCenter", 0, vp)
        self.assertEqual((x, y, p), (300, 250, "ViewportCenter"))
        x, y, p = compute_position((0, 0, 0, 0), (200, 100), "ViewportTopEnd", 16, vp)
        self.assertEqual((x, y, p), (584, 16, "ViewportTopEnd"))


if __name__ == "__main__":
    unittest.main()
