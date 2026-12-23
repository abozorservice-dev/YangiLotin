"""Generate docs/install-preview.png showing both Windows Installer and macOS DMG side by side."""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter


def font(name: str, size: int) -> ImageFont.FreeTypeFont:
    p = Path("C:/Windows/Fonts") / name
    if p.exists():
        return ImageFont.truetype(str(p), size)
    return ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", size)


def rounded_rect(draw: ImageDraw.ImageDraw, box, radius: int, fill=None, outline=None, width: int = 1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def draw_switch(draw: ImageDraw.ImageDraw, x: int, y: int, w: int = 48, h: int = 28):
    rounded_rect(draw, (x, y, x + w, y + h), radius=h // 2, fill=(255, 59, 48, 255))
    pad = 3
    d = h - pad * 2
    draw.ellipse((x + w - pad - d, y + pad, x + w - pad, y + pad + d), fill=(255, 255, 255, 255))


def add_shadow(canvas: Image.Image, box, radius: int):
    x0, y0, x1, y1 = box
    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((x0, y0 + 10, x1, y1 + 10), radius=radius, fill=(20, 20, 30, 34))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=22))
    canvas.alpha_composite(sh)


def draw_macos_applications_folder(canvas: Image.Image, x: int, y: int, size: int = 116) -> None:
    """Draw a glossy authentic macOS blue Applications folder icon with subtle App-Store 'A' emblem."""
    # Render at 3x for razor-sharp anti-aliasing
    sc = 3
    W = size * sc
    H = size * sc
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Soft drop shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle(
        (int(W * 0.06), int(H * 0.24), int(W * 0.94), int(H * 0.92)),
        radius=int(W * 0.10),
        fill=(14, 58, 120, 62),
    )
    sh = sh.filter(ImageFilter.GaussianBlur(radius=14))
    im.alpha_composite(sh)
    d = ImageDraw.Draw(im)

    # Back folder tab (deeper sky blue)
    tab_x0, tab_y0 = int(W * 0.06), int(H * 0.13)
    tab_x1, tab_y1 = int(W * 0.46), int(H * 0.34)
    d.rounded_rectangle((tab_x0, tab_y0, tab_x1, tab_y1), radius=int(W * 0.06), fill=(48, 152, 240, 255))
    d.rounded_rectangle(
        (int(W * 0.06), int(H * 0.20), int(W * 0.94), int(H * 0.86)),
        radius=int(W * 0.09),
        fill=(48, 152, 240, 255),
    )

    # Front folder body with smooth vertical macOS blue gradient
    fx0, fy0 = int(W * 0.06), int(H * 0.27)
    fx1, fy1 = int(W * 0.94), int(H * 0.88)
    grad = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grad)
    top_col = (108, 198, 255)
    bot_col = (34, 136, 238)
    for py in range(fy0, fy1 + 1):
        t = (py - fy0) / max(1, fy1 - fy0)
        r = int(top_col[0] + (bot_col[0] - top_col[0]) * t)
        g = int(top_col[1] + (bot_col[1] - top_col[1]) * t)
        b = int(top_col[2] + (bot_col[2] - top_col[2]) * t)
        gd.line((fx0, py, fx1, py), fill=(r, g, b, 255))

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle((fx0, fy0, fx1, fy1), radius=int(W * 0.09), fill=255)
    im.paste(grad, (0, 0), mask)
    d = ImageDraw.Draw(im)

    # Crisp top highlight ridge along folder edge
    d.line((fx0 + int(W * 0.08), fy0 + 2, fx1 - int(W * 0.08), fy0 + 2), fill=(176, 226, 255, 190), width=4)

    # Embossed macOS Applications geometric "A" (3 rounded bars forming the iconic Apple App Store A)
    cx = W * 0.50
    top_y = H * 0.40
    bot_y = H * 0.74
    bar_w = int(W * 0.052)
    emboss_dark = (22, 102, 196, 150)
    emboss_light = (140, 212, 255, 120)

    def draw_capsule(p0, p1, col, width):
        d.line([p0, p1], fill=col, width=width)
        rad = width // 2
        d.ellipse((p0[0] - rad, p0[1] - rad, p0[0] + rad, p0[1] + rad), fill=col)
        d.ellipse((p1[0] - rad, p1[1] - rad, p1[0] + rad, p1[1] + rad), fill=col)

    # Slight light bevel below, deeper blue fill on top (authentic macOS engraved folder glyph)
    for dy, col in [(3, emboss_light), (0, emboss_dark)]:
        # Left diagonal stroke
        draw_capsule((cx + W * 0.015, top_y + dy), (cx - W * 0.145, bot_y + dy), col, bar_w)
        # Right diagonal stroke
        draw_capsule((cx - W * 0.015, top_y + dy), (cx + W * 0.145, bot_y + dy), col, bar_w)
        # Horizontal crossbar
        draw_capsule((cx - W * 0.19, H * 0.655 + dy), (cx + W * 0.19, H * 0.655 + dy), col, bar_w)

    icon = im.resize((size, size), Image.LANCZOS)
    canvas.alpha_composite(icon, (x, y))


def main() -> None:
    root = Path(__file__).resolve().parent.parent
    logo = Image.open(root / "assets" / "logo-fullbleed.png").convert("RGBA")

    W, H = 1280, 560
    canvas = Image.new("RGBA", (W, H), (245, 245, 249, 255))
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((80, -80, 620, 420), fill=(255, 59, 48, 22))
    gd.ellipse((680, 140, 1240, 620), fill=(255, 59, 48, 18))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=80))
    canvas.alpha_composite(glow)

    f_badge = font("segoeuib.ttf", 14)
    f_title = font("segoeuib.ttf", 22)
    f_sub = font("segoeui.ttf", 14)
    f_row = font("seguisb.ttf", 15)
    f_btn = font("segoeuib.ttf", 15)
    f_cap = font("segoeuib.ttf", 11)
    f_small = font("segoeui.ttf", 13)

    # LEFT CARD: Windows Installer Preview
    lbox = (52, 42, 608, 518)
    add_shadow(canvas, lbox, 24)
    draw = ImageDraw.Draw(canvas)
    rounded_rect(draw, lbox, 24, fill=(242, 242, 247, 255), outline=(224, 224, 232, 255))

    rounded_rect(draw, (76, 62, 224, 90), 14, fill=(255, 238, 237, 255))
    draw.text((92, 67), "Windows 10 / 11", font=f_badge, fill=(215, 0, 21, 255))

    ic1 = logo.resize((68, 68), Image.LANCZOS)
    canvas.paste(ic1, (296, 86), ic1)
    draw = ImageDraw.Draw(canvas)

    tb = draw.textbbox((0, 0), "YangiLotin", font=f_title)
    draw.text((330 - (tb[2] - tb[0]) // 2, 162), "YangiLotin", font=f_title, fill=(28, 28, 30, 255))
    sb = draw.textbbox((0, 0), "Yangi o‘zbek lotin alifbosi", font=f_sub)
    draw.text((330 - (sb[2] - sb[0]) // 2, 192), "Yangi o‘zbek lotin alifbosi", font=f_sub, fill=(142, 142, 147, 255))

    # Options Card
    rounded_rect(draw, (86, 226, 574, 326), 16, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    draw.text((106, 242), "Windows bilan ishga tushsin", font=f_row, fill=(28, 28, 30, 255))
    draw_switch(draw, 506, 238)
    draw.line((106, 276, 554, 276), fill=(229, 229, 234, 255), width=1)
    draw.text((106, 290), "Ish stolida yorliq yaratish", font=f_row, fill=(28, 28, 30, 255))
    draw_switch(draw, 506, 286)

    # Path Card
    rounded_rect(draw, (86, 340, 574, 404), 16, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    draw.text((106, 351), "O‘RNATISH MANZILI", font=f_cap, fill=(142, 142, 147, 255))
    draw.text((106, 372), "C:\\Users\\...\\AppData\\Local\\Programs\\YangiLotin", font=f_small, fill=(28, 28, 30, 255))

    # Buttons
    rounded_rect(draw, (86, 424, 236, 470), 13, fill=(232, 232, 237, 255))
    draw.text((117, 437), "Bekor qilish", font=f_btn, fill=(28, 28, 30, 255))
    rounded_rect(draw, (248, 424, 574, 470), 13, fill=(255, 59, 48, 255))
    draw.text((374, 437), "O‘rnatish", font=f_btn, fill=(255, 255, 255, 255))

    # RIGHT CARD: macOS DMG Drag-to-Applications Preview
    rbox = (672, 42, 1228, 518)
    add_shadow(canvas, rbox, 24)
    draw = ImageDraw.Draw(canvas)
    rounded_rect(draw, rbox, 24, fill=(255, 255, 255, 255), outline=(224, 224, 232, 255))

    # Traffic lights + badge
    for idx, col in enumerate([(255, 95, 86, 255), (255, 189, 46, 255), (39, 201, 63, 255)]):
        cx = 696 + idx * 20
        draw.ellipse((cx, 62, cx + 12, 74), fill=col)

    rounded_rect(draw, (1052, 58, 1204, 86), 14, fill=(255, 238, 237, 255))
    draw.text((1074, 63), "macOS Universal", font=font("segoeuib.ttf", 13), fill=(215, 0, 21, 255))

    draw.text((774, 61), "YangiLotin-macOS.dmg", font=f_row, fill=(72, 72, 78, 255))

    # Drag showcase area
    rounded_rect(draw, (704, 108, 1196, 368), 20, fill=(246, 246, 250, 255), outline=(234, 234, 240, 255))

    ic2 = logo.resize((112, 112), Image.LANCZOS)
    canvas.paste(ic2, (760, 168), ic2)
    draw = ImageDraw.Draw(canvas)
    draw.text((774, 294), "YangiLotin.app", font=f_row, fill=(28, 28, 30, 255))

    # Clean red drag arrow
    draw.line((906, 224, 992, 224), fill=(255, 59, 48, 255), width=5)
    draw.polygon([(998, 224), (980, 212), (980, 236)], fill=(255, 59, 48, 255))

    # Authentic macOS Blue Applications Folder icon
    draw_macos_applications_folder(canvas, 1024, 166, size=116)
    draw = ImageDraw.Draw(canvas)
    draw.text((1036, 294), "Applications", font=f_row, fill=(28, 28, 30, 255))

    # macOS quick steps below
    steps = [
        "1. YangiLotin.app ni Applications papkasiga tortib qo‘ying",
        "2. System Settings -> Privacy & Security -> Accessibility ruxsati",
        "3. Yuqori menyu panelida qizil Ş belgisi paydo bo‘ladi",
    ]
    sy = 394
    for s in steps:
        draw.text((712, sy), s, font=f_sub, fill=(72, 72, 78, 255))
        sy += 34

    out = root / "docs" / "install-preview.png"
    canvas.convert("RGB").save(out, format="PNG", optimize=True)
    print(f"Saved {out} ({out.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
