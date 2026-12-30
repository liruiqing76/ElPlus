"""生成截图基线总览拼图（artifacts/m1-contact-sheet.png）。

用法：python tools/contact_sheet.py  （在仓库根目录下执行）
规则：动态统计 artifacts/shots 下的有效 PNG 截图（跳过历史残留文件）。
"""
from __future__ import annotations

import glob
import os
import re

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SHOTS = os.path.join(ROOT, "artifacts", "shots")
OUT = os.path.join(ROOT, "artifacts", "m1-contact-sheet.png")

# 已废弃的残留截图（内容与 41~43 重复）
STALE = {"42-skeleton-segmented-dark.png", "43-skeleton-segmented-compact.png"}

PAGES = {
    "badge-avatar": "Badge / Avatar",
    "card-alert": "Card / Alert",
    "empty-result": "Empty / Result",
    "overview": "总览",
    "components": "Button",
    "typography": "Typography",
    "segmented": "Segmented",
    "skeleton": "Skeleton",
    "progress": "Progress",
    "composite": "组合样例",
    "overlay": "Overlay",
    "icons": "Icons",
    "theme": "主题",
    "layout": "Space / Divider",
    "link": "Link",
    "tag": "Tag",
}
VARIANTS = {
    "light": "浅色 Light",
    "dark": "深色 Dark",
    "compact": "紧凑 Compact",
    "purple": "紫色主题",
    "rounded": "圆角主题",
    "high-contrast": "高对比",
    "high-contrast-dark": "高对比 · 深色",
    "top-start": "顶左定位",
    "left-flip": "左翻转移位",
    "modal": "模态遮罩",
}

# 版式（像素）：5 列 × 10 行
COLS = 5
CARD_W, CARD_H = 304, 252
IMG_W, IMG_H = 280, 183
GAP = 16
PAD = 32
HEADER = 84

BG = (244, 246, 249)
CARD = (255, 255, 255)
BORDER = (228, 231, 237)
INK = (48, 49, 51)
MUTED = (144, 147, 153)
ACCENT = (26, 148, 232)


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    path = r"C:\Windows\Fonts\msyhbd.ttc" if bold else r"C:\Windows\Fonts\msyh.ttc"
    return ImageFont.truetype(path, size)


def parse(name: str):
    m = re.match(r"^(\d+)-(.+)\.png$", name)
    if not m:
        raise ValueError(name)
    no, rest = m.group(1), m.group(2)
    page_key = ""
    for key in sorted(PAGES, key=len, reverse=True):
        if rest == key or rest.startswith(key + "-"):
            page_key = key
            break
    variant = rest[len(page_key):].lstrip("-") or "light"
    return no, PAGES.get(page_key, page_key or rest), VARIANTS.get(variant, variant)


def rounded_thumb(im: Image.Image, size, radius=6):
    thumb = im.convert("RGB").resize(size, Image.Resampling.LANCZOS)
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), radius=radius, fill=255)
    out = Image.new("RGB", size, CARD)
    out.paste(thumb, (0, 0), mask)
    return out


def main() -> None:
    names = sorted(
        os.path.basename(p) for p in glob.glob(os.path.join(SHOTS, "*.png"))
    )
    names = [n for n in names if n not in STALE]
    if not names:
        raise SystemExit(f"没有找到可用的 PNG 截图：{SHOTS}")

    rows = (len(names) + COLS - 1) // COLS
    width = PAD * 2 + COLS * CARD_W + (COLS - 1) * GAP
    height = PAD + HEADER + rows * CARD_H + (rows - 1) * GAP + PAD
    sheet = Image.new("RGB", (width, height), BG)
    d = ImageDraw.Draw(sheet)

    f_title = load_font(30, bold=True)
    f_sub = load_font(15)
    f_no = load_font(15, bold=True)
    f_name = load_font(15, bold=True)
    f_var = load_font(12)
    f_badge = load_font(14, bold=True)

    # 顶部标题
    with Image.open(os.path.join(SHOTS, names[0])) as first:
        first_size = first.size
    d.text((PAD, PAD - 2), "ElPlus 截图基线总览", font=f_title, fill=INK)
    d.text((PAD, PAD + 42), f"{len(names)} 张 · {first_size[0]} × {first_size[1]} · 浅色 / 深色 / 多主题离屏实拍", font=f_sub, fill=MUTED)
    badge = f"共 {len(names)} 张"
    bw = d.textlength(badge, font=f_badge) + 28
    bx = width - PAD - bw
    d.rounded_rectangle((bx, PAD + 4, bx + bw, PAD + 38), radius=17, fill=(232, 244, 253))
    d.text((bx + 14, PAD + 11), badge, font=f_badge, fill=ACCENT)

    for idx, name in enumerate(names):
        no, page, variant = parse(name)
        r, c = divmod(idx, COLS)
        x = PAD + c * (CARD_W + GAP)
        y = PAD + HEADER + r * (CARD_H + GAP)

        d.rounded_rectangle((x, y, x + CARD_W, y + CARD_H), radius=12, fill=CARD, outline=BORDER, width=1)

        src = Image.open(os.path.join(SHOTS, name))
        thumb = rounded_thumb(src, (IMG_W, IMG_H))
        sheet.paste(thumb, (x + (CARD_W - IMG_W) // 2, y + 12))

        ty = y + 12 + IMG_H + 12
        d.text((x + 12, ty), no, font=f_no, fill=ACCENT)
        d.text((x + 12 + 26, ty), page, font=f_name, fill=INK)
        d.text((x + 12, ty + 24), variant, font=f_var, fill=MUTED)

    sheet.save(OUT, optimize=True)
    print("saved", OUT, sheet.size, f"{os.path.getsize(OUT) / 1024:.0f} KB")


if __name__ == "__main__":
    main()
