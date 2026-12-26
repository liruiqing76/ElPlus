"""截图像素基线对比工具（P3-4，对应 BACKLOG E-04）。

用法：
  python tools/visual_diff.py <baseline_dir> <current_dir> [--diff-dir <out>] [--max-diff-ratio 0.01] [--pixel-tolerance 16]

特性：
- 零强制第三方依赖：优先使用 Pillow（若已安装），未安装时自动退回纯标准库 zlib + struct
  解析/输出 8-bit RGB/RGBA PNG（覆盖 WPF PngBitmapEncoder 与 WinForms Bitmap.Save）。
- 返回码：所有基线图差异比例均 <= max-diff-ratio 返回 0；任一超阈值、缺图或尺寸不符返回 1。
- 产出差异高亮图（变化像素标亮品红，未变化像素淡化为灰度原图）与 Markdown 汇总表。
"""
from __future__ import annotations

import argparse
import os
import pathlib
import struct
import sys
import zlib

try:
    from PIL import Image  # type: ignore
except ImportError:  # pragma: no cover - 纯标准库回退路径
    Image = None

# 中文输出在非 UTF-8 locale 的管道 / 文件重定向下（如英文 Windows 的 cp1252）会抛
# UnicodeEncodeError，统一把标准流重配为 UTF-8，保证脚本在任何环境下可运行。
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8")
    except (AttributeError, ValueError, OSError):  # pragma: no cover - 已被替换的流 / 非 TTY
        pass


def _paeth(a: int, b: int, c: int) -> int:
    p = a + b - c
    pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
    if pa <= pb and pa <= pc:
        return a
    return b if pb <= pc else c


def _read_png_stdlib(path: pathlib.Path) -> tuple[int, int, bytes, int]:
    """纯标准库读取 8-bit RGB/RGBA 非隔行 PNG，返回 (width, height, rgb_bytes, bpp=3)。"""
    raw = path.read_bytes()
    if raw[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"非 PNG 文件: {path}")

    pos = 8
    width = height = bit_depth = color_type = 0
    idat_parts: list[bytes] = []
    while pos < len(raw):
        length, ctype = struct.unpack(">I4s", raw[pos : pos + 8])
        data = raw[pos + 8 : pos + 8 + length]
        pos += 12 + length
        if ctype == b"IHDR":
            width, height, bit_depth, color_type, comp, filt, interlace = struct.unpack(">IIBBBBB", data)
            if bit_depth != 8 or color_type not in (2, 6) or comp != 0 or filt != 0 or interlace != 0:
                raise ValueError(f"不支持的 PNG 格式 (depth={bit_depth}, color={color_type}, interlace={interlace}): {path}")
        elif ctype == b"IDAT":
            idat_parts.append(data)
        elif ctype == b"IEND":
            break

    bpp = 3 if color_type == 2 else 4
    stride = width * bpp
    decompressed = zlib.decompress(b"".join(idat_parts))
    recon = bytearray(height * stride)
    src_off = 0
    for y in range(height):
        ftype = decompressed[src_off]
        src_off += 1
        row_start = y * stride
        prev_start = (y - 1) * stride
        for x in range(stride):
            v = decompressed[src_off + x]
            a = recon[row_start + x - bpp] if x >= bpp else 0
            b = recon[prev_start + x] if y > 0 else 0
            c = recon[prev_start + x - bpp] if (y > 0 and x >= bpp) else 0
            if ftype == 0:
                r = v
            elif ftype == 1:
                r = (v + a) & 0xFF
            elif ftype == 2:
                r = (v + b) & 0xFF
            elif ftype == 3:
                r = (v + ((a + b) >> 1)) & 0xFF
            elif ftype == 4:
                r = (v + _paeth(a, b, c)) & 0xFF
            else:
                raise ValueError(f"未知 PNG 过滤类型 {ftype}: {path}")
            recon[row_start + x] = r
        src_off += stride

    if bpp == 3:
        return width, height, bytes(recon), 3

    # RGBA -> RGB（直接剥离 alpha 通道用于对比）
    rgb = bytearray(width * height * 3)
    j = 0
    for i in range(0, len(recon), 4):
        rgb[j] = recon[i]
        rgb[j + 1] = recon[i + 1]
        rgb[j + 2] = recon[i + 2]
        j += 3
    return width, height, bytes(rgb), 3


def _write_png_stdlib(path: pathlib.Path, width: int, height: int, rgb: bytes) -> None:
    """纯标准库写出 8-bit RGB PNG。"""
    def chunk(ctype: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(ctype + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + ctype + data + struct.pack(">I", crc)

    stride = width * 3
    rows = bytearray()
    for y in range(height):
        rows.append(0)  # filter None
        rows.extend(rgb[y * stride : (y + 1) * stride])

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", zlib.compress(bytes(rows), 6)) + chunk(b"IEND", b"")
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)


def _load_rgb(path: pathlib.Path) -> tuple[int, int, bytes]:
    if Image is not None:
        with Image.open(path) as im:
            rgb = im.convert("RGB")
            return rgb.width, rgb.height, rgb.tobytes()
    w, h, data, _ = _read_png_stdlib(path)
    return w, h, data


def _save_rgb(path: pathlib.Path, width: int, height: int, rgb: bytes) -> None:
    if Image is not None:
        path.parent.mkdir(parents=True, exist_ok=True)
        Image.frombytes("RGB", (width, height), rgb).save(path, optimize=True)
    else:
        _write_png_stdlib(path, width, height, rgb)


def diff_pair(base_path: pathlib.Path, cur_path: pathlib.Path, pixel_tolerance: int, build_diff: bool = False) -> tuple[float, int, bytes | None, int, int]:
    """对比两张 PNG，返回 (diff_ratio, diff_pixels, diff_rgb_bytes_or_none, width, height)。"""
    bw, bh, brgb = _load_rgb(base_path)
    cw, ch, crgb = _load_rgb(cur_path)
    if (bw, bh) != (cw, ch):
        raise ValueError(f"尺寸不一致: baseline={bw}x{bh}, current={cw}x{ch}")

    stride = bw * 3
    tol = pixel_tolerance
    if brgb == crgb:
        if not build_diff:
            return 0.0, 0, None, bw, bh
        out = bytearray(len(brgb))
        for i in range(0, len(brgb), 3):
            gray = (brgb[i] * 77 + brgb[i + 1] * 150 + brgb[i + 2] * 29) >> 8
            faded = 128 + (gray >> 1)
            out[i] = faded
            out[i + 1] = faded
            out[i + 2] = faded
        return 0.0, 0, bytes(out), bw, bh

    diff_pixels = 0
    out = bytearray(brgb) if build_diff else None
    for y in range(bh):
        row_off = y * stride
        row_end = row_off + stride
        b_row = brgb[row_off:row_end]
        c_row = crgb[row_off:row_end]
        if b_row == c_row:
            if out is not None:
                for i in range(row_off, row_end, 3):
                    gray = (brgb[i] * 77 + brgb[i + 1] * 150 + brgb[i + 2] * 29) >> 8
                    faded = 128 + (gray >> 1)
                    out[i] = faded
                    out[i + 1] = faded
                    out[i + 2] = faded
            continue
        for i in range(row_off, row_end, 3):
            br, bg, bb = brgb[i], brgb[i + 1], brgb[i + 2]
            if abs(br - crgb[i]) > tol or abs(bg - crgb[i + 1]) > tol or abs(bb - crgb[i + 2]) > tol:
                diff_pixels += 1
                if out is not None:
                    out[i] = 255
                    out[i + 1] = 20
                    out[i + 2] = 147
            elif out is not None:
                gray = (br * 77 + bg * 150 + bb * 29) >> 8
                faded = 128 + (gray >> 1)
                out[i] = faded
                out[i + 1] = faded
                out[i + 2] = faded

    total = bw * bh
    ratio = diff_pixels / total if total > 0 else 0.0
    return ratio, diff_pixels, bytes(out) if out is not None else None, bw, bh


def main() -> int:
    parser = argparse.ArgumentParser(description="ElPlus 截图像素基线对比工具")
    parser.add_argument("baseline_dir", help="基线截图目录（如 artifacts/winforms-shots）")
    parser.add_argument("current_dir", help="本次实拍截图目录")
    parser.add_argument("--diff-dir", default="", help="可选：输出差异高亮 PNG 的目录")
    parser.add_argument("--max-diff-ratio", type=float, default=0.01, help="允许的最大变化像素比例（默认 0.01 即 1%%）")
    parser.add_argument("--pixel-tolerance", type=int, default=16, help="单通道容差（0-255，默认 16）")
    parser.add_argument("--ignore", action="append", default=[], help="忽略的文件名（可多次传入）")
    parser.add_argument(
        "--github-annotate",
        action="store_true",
        help="CI 用：对每个超阈值项输出一条 ::error:: workflow command，GitHub 会显示为 annotation",
    )
    args = parser.parse_args()

    base_dir = pathlib.Path(args.baseline_dir)
    cur_dir = pathlib.Path(args.current_dir)
    diff_dir = pathlib.Path(args.diff_dir) if args.diff_dir else None
    ignore = set(args.ignore)

    base_files = sorted(p.name for p in base_dir.glob("*.png") if p.name not in ignore)
    if not base_files:
        print(f"ERROR: 基线目录无 PNG 文件: {base_dir}", file=sys.stderr)
        return 2

    print("| 截图 | 变化像素比例 | 变化像素数 | 状态 |")
    print("|---|---:|---:|---|")

    failures: list[str] = []
    for name in base_files:
        bp = base_dir / name
        cp = cur_dir / name
        if not cp.exists():
            print(f"| `{name}` | 100.00% | - | FAIL (缺失实拍图) |")
            failures.append(f"{name}: 缺失")
            continue
        try:
            ratio, diff_px, _, w, h = diff_pair(bp, cp, args.pixel_tolerance, build_diff=False)
        except ValueError as ex:
            print(f"| `{name}` | 100.00% | - | FAIL ({ex}) |")
            failures.append(f"{name}: {ex}")
            continue

        passed = ratio <= args.max_diff_ratio
        status = "PASS" if passed else "FAIL"
        print(f"| `{name}` | {ratio * 100:.3f}% | {diff_px} | {status} |")
        if not passed:
            failures.append(f"{name}: {ratio * 100:.3f}% > {args.max_diff_ratio * 100:.3f}%")
            if diff_dir is not None:
                _, _, diff_rgb, w, h = diff_pair(bp, cp, args.pixel_tolerance, build_diff=True)
                assert diff_rgb is not None
                _save_rgb(diff_dir / name, w, h, diff_rgb)

    if failures:
        print(f"\n视觉基线对比失败：{len(failures)} / {len(base_files)} 项超阈值。", file=sys.stderr)
        for item in failures:
            print(f"  - {item}", file=sys.stderr)
        if args.github_annotate:
            # GitHub Actions runner 对 stdout/stderr 中的 ::error:: 均会记为 annotation（公开 API 可读）；
            # CI 里 stdout 常被重定向进报告文件，故走 stderr 保证必达
            limit = 50
            for item in failures[:limit]:
                print(f"::error::视觉基线漂移超阈值 {item}", file=sys.stderr)
            if len(failures) > limit:
                print(f"::error::视觉基线漂移超阈值（其余 {len(failures) - limit} 项从略）", file=sys.stderr)
        return 1

    print(f"\n视觉基线对比全部通过（{len(base_files)} 项，阈值 {args.max_diff_ratio * 100:.2f}%，容差 {args.pixel_tolerance}）。")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
