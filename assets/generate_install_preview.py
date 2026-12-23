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

    # Stylized macOS Applications folder badge
    rounded_rect(draw, (1026, 168, 1138, 280), 24, fill=(234, 242, 255, 255), outline=(196, 216, 248, 255), width=2)
    draw.text((1065, 200), "A", font=font("segoeuib.ttf", 44), fill=(0, 122, 255, 255))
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
