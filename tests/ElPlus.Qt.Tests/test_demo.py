"""演示应用与截图流程测试（离屏）。"""

from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

import _bootstrap as boot

app = boot.get_app()

from PySide6.QtGui import QImage

from elqt import ElBuiltInThemes, ElTheme
from elqt.demo.app import DemoWindow, build_all_pages, run
from elqt.overlay import ElOverlayManager


class DemoAppTests(unittest.TestCase):
    def setUp(self):
        boot.reset_app_state()
        ElOverlayManager.close_all()

    def tearDown(self):
        ElOverlayManager.close_all()
        boot.reset_app_state()

    def test_build_all_pages(self):
        pages = build_all_pages()
        self.assertEqual(len(pages), 15)
        keys = [key for key, _ in pages]
        self.assertEqual(
            keys,
            [
                "overview",
                "basic",
                "display",
                "form",
                "datetime",
                "feedback",
                "data",
                "advanced",
                "charts",
                "document",
                "ai",
                "ai-cards",
                "layout",
                "misc",
                "themes",
            ],
        )
        for key, page in pages:
            page.resize(1000, 760)
            page.show()
            boot.process_events(app)
            pix = page.grab()
            self.assertGreater(pix.width(), 100)
            self.assertGreater(pix.height(), 100)
            self.assertFalse(pix.isNull())
            page.close()

    def test_demo_window_theme_switching(self):
        window = DemoWindow({})
        self.assertEqual((window.width(), window.height()), (1180, 800))
        window.resize(1000, 720)
        window.show()
        boot.process_events(app)
        ElTheme.apply("Light")
        boot.process_events(app)
        light = window.grab().toImage()
        light_bg = light.pixelColor(300, 300)
        ElTheme.apply("Dark")
        boot.process_events(app)
        dark = window.grab().toImage()
        dark_bg = dark.pixelColor(300, 300)
        self.assertNotEqual(light_bg, dark_bg)
        for spec in ElBuiltInThemes.all():
            ElTheme.apply_theme(spec.name)
            boot.process_events(app, 2)
            self.assertEqual(ElTheme.current_theme().name, spec.name)
        window.close()
        window.deleteLater()
        boot.process_events(app, 4)

    def test_screenshot_command_writes_pngs(self):
        with tempfile.TemporaryDirectory() as tmp:
            code = run(["--screenshot", tmp])
            self.assertEqual(code, 0)
            files = sorted(Path(tmp).glob("*.png"))
            self.assertEqual(len(files), 32)
            for path in files:
                self.assertGreater(path.stat().st_size, 1000, path.name)
                image = QImage(str(path))
                self.assertEqual((image.width(), image.height()), (1180, 800), path.name)
            names = {p.name for p in files}
            self.assertIn("01-overview-light.png", names)
            self.assertIn("01-overview-dark.png", names)
            self.assertIn("06-feedback-dialog-light.png", names)
            self.assertIn("09-charts-light.png", names)
            self.assertIn("11-ai-dark.png", names)
            self.assertIn("14-misc-light.png", names)
            self.assertIn("15-themes-light.png", names)
            self.assertIn("15-themes-dark.png", names)
        # 截图流程会切换主题，恢复默认
        ElTheme.apply("Light")


if __name__ == "__main__":
    unittest.main()
