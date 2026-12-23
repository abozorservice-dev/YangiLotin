"""Generate macOS (.icns, PNGs) and Windows (.ico, tray icons, PNGs) assets for YangiLotin."""
from __future__ import annotations

import io
import math
import struct
import sys
from pathlib import Path
from PIL import Image, ImageEnhance, ImageFilter, ImageDraw


def remove_white_background(img: Image.Image) -> Image.Image:
    """Remove the outer pure-white background outside the squircle with smooth anti-aliased edges."""
    rgba = img.convert("RGBA")
    w, h = rgba.size
    px = rgba.load()

    # Find bounding box of the non-white squircle icon
    min_x, min_y, max_x, max_y = w, h, 0, 0
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            # Background is near-white (>242 in all channels)
            if r < 238 or g < 238 or b < 238:
                if x < min_x:
                    min_x = x
                if y < min_y:
                    min_y = y
                if x > max_x:
                    max_x = x
                if y > max_y:
                    max_y = y

    # Tighten slightly to trim the faint drop shadow outside the squircle edge
    crop_pad = max(2, int((max_x - min_x) * 0.004))
    box = (
        max(0, min_x + crop_pad),
        max(0, min_y + crop_pad),
        min(w, max_x - crop_pad),
        min(h, max_y - crop_pad),
    )
    cropped = rgba.crop(box)

    # Make square
    cw, ch = cropped.size
    side = min(cw, ch)
    dx = (cw - side) // 2
    dy = (ch - side) // 2
    square = cropped.crop((dx, dy, dx + side, dy + side)).resize((1024, 1024), Image.LANCZOS)

    # Build a crisp high-res superellipse (macOS squircle, n=5) mask at 2x and downsample for smooth AA
    hi = 2048
    mask_hi = Image.new("L", (hi, hi), 0)
    mpx = mask_hi.load()
    half = hi / 2.0
    # Slight inset (0.992) ensures zero white edge halo from original JPG
    rad = half * 0.990
    n = 4.6  # matches Apple squircle curvature closely
    inv_rad = 1.0 / rad
    for y in range(hi):
        ay = abs((y + 0.5 - half) * inv_rad)
        ay_n = ay ** n
        if ay_n >= 1.0:
            continue
        # x_max where ax^n + ay^n <= 1
        x_lim = ((1.0 - ay_n) ** (1.0 / n)) * rad
        x0 = max(0, int(math.ceil(half - x_lim)))
        x1 = min(hi - 1, int(math.floor(half + x_lim)))
        for x in range(x0, x1 + 1):
            mpx[x, y] = 255

    mask = mask_hi.resize((1024, 1024), Image.LANCZOS)
    result = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    result.paste(square, (0, 0), mask)
    return result


def add_macos_padding(squircle_1024: Image.Image) -> Image.Image:
    """Place squircle on 1024x1024 canvas with macOS HIG ~824px icon area + subtle drop shadow."""
    canvas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    inner_size = 824
    offset = (1024 - inner_size) // 2
    icon = squircle_1024.resize((inner_size, inner_size), Image.LANCZOS)

    # Subtle macOS drop shadow
    shadow_alpha = icon.split()[3].point(lambda a: int(a * 0.28))
    shadow = Image.new("RGBA", (inner_size, inner_size), (0, 18, 20, 255))
    shadow.putalpha(shadow_alpha)
    shadow_canvas = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    shadow_canvas.paste(shadow, (offset, offset + 14), shadow)
    shadow_canvas = shadow_canvas.filter(ImageFilter.GaussianBlur(radius=18))

    canvas = Image.alpha_composite(canvas, shadow_canvas)
    canvas.paste(icon, (offset, offset), icon)
    return canvas


def build_icns(macos_1024: Image.Image, out_path: Path) -> None:
    """Write a valid Apple .icns file containing PNG chunks for all standard & Retina sizes."""
    slots = [
        (b"icp4", 16),
        (b"icp5", 32),
        (b"icp6", 64),
        (b"ic07", 128),
        (b"ic08", 256),
        (b"ic09", 512),
        (b"ic10", 1024),
        (b"ic11", 32),   # 16@2x
        (b"ic12", 64),   # 32@2x
        (b"ic13", 256),  # 128@2x
        (b"ic14", 512),  # 256@2x
    ]
    chunks = []
    for tag, size in slots:
        resized = macos_1024.resize((size, size), Image.LANCZOS)
        buf = io.BytesIO()
        resized.save(buf, format="PNG", optimize=True)
        png_bytes = buf.getvalue()
        chunks.append(tag + struct.pack(">I", len(png_bytes) + 8) + png_bytes)

    body = b"".join(chunks)
    header = b"icns" + struct.pack(">I", len(body) + 8)
    out_path.write_bytes(header + body)


def make_inactive_icon(squircle_1024: Image.Image) -> Image.Image:
    """Create a muted slate-gray version of the icon for paused/disabled tray state."""
    r, g, b, a = squircle_1024.split()
    gray = ImageEnhance.Color(squircle_1024.convert("RGB")).enhance(0.08)
    gray = ImageEnhance.Brightness(gray).enhance(0.92)
    out = gray.convert("RGBA")
    # Slightly reduce overall opacity on the foreground to visually distinguish paused state
    out.putalpha(a.point(lambda v: int(v * 0.85)))
    # Add subtle diagonal muted indicator pill or keep super clean gray badge
    return out


def main() -> None:
    root = Path(__file__).resolve().parent
    src_path = Path(sys.argv[1]) if len(sys.argv) > 1 else root / "raw-source.jpg"
    if not src_path.exists():
        raise FileNotFoundError(f"Source image not found: {src_path}")

    raw = Image.open(src_path)
    squircle = remove_white_background(raw)
    macos_1024 = add_macos_padding(squircle)

    # Save master transparent icons
    macos_1024.save(root / "logo-source.png", format="PNG", optimize=True)
    squircle.save(root / "logo-fullbleed.png", format="PNG", optimize=True)

    mac_dir = root / "macos"
    win_dir = root / "windows"
    mac_dir.mkdir(parents=True, exist_ok=True)
    win_dir.mkdir(parents=True, exist_ok=True)

    # macOS .icns + 128px UI logo
    build_icns(macos_1024, mac_dir / "AppIcon.icns")
    macos_1024.resize((256, 256), Image.LANCZOS).save(mac_dir / "logo_256.png", optimize=True)

    # Windows .ico (full-bleed squircle looks sharpest at 16/24/32px in Windows taskbar & tray!)
    ico_sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
    squircle.save(win_dir / "app.ico", format="ICO", sizes=ico_sizes)
    squircle.save(win_dir / "tray_on.ico", format="ICO", sizes=[(16, 16), (24, 24), (32, 32), (48, 48)])

    inactive = make_inactive_icon(squircle)
    inactive.save(win_dir / "tray_off.ico", format="ICO", sizes=[(16, 16), (24, 24), (32, 32), (48, 48)])

    squircle.resize((128, 128), Image.LANCZOS).save(win_dir / "logo_128.png", optimize=True)
    squircle.resize((256, 256), Image.LANCZOS).save(win_dir / "logo_256.png", optimize=True)

    print("Generated all macOS and Windows icons successfully!")
    for p in sorted(list(mac_dir.glob("*")) + list(win_dir.glob("*")) + [root / "logo-source.png"]):
        print(f"  {p.relative_to(root)} ({p.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
