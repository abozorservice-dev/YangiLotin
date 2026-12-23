"""Generate a crisp Apple-style showcase image (docs/preview.png) for the YangiLotin GitHub README."""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter


def font(name: str, size: int) -> ImageFont.FreeTypeFont:
    candidates = [
        Path("C:/Windows/Fonts") / name,
        Path("C:/Windows/Fonts/segoeui.ttf"),
    ]
    for p in candidates:
        if p.exists():
            return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def rounded_rect(draw: ImageDraw.ImageDraw, box, radius: int, fill=None, outline=None, width: int = 1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def draw_switch(draw: ImageDraw.ImageDraw, x: int, y: int, w: int = 56, h: int = 32, on: bool = True):
    color = (255, 59, 48, 255) if on else (228, 228, 232, 255)
    rounded_rect(draw, (x, y, x + w, y + h), radius=h // 2, fill=color)
    pad = 3
    d = h - pad * 2
    kx = (x + w - pad - d) if on else (x + pad)
    draw.ellipse((kx, y + pad, kx + d, y + pad + d), fill=(255, 255, 255, 255))


def draw_shadow_card(canvas: Image.Image, box, radius: int, shadow_alpha: int = 32, blur: int = 22):
    x0, y0, x1, y1 = box
    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sd.rounded_rectangle((x0, y0 + 10, x1, y1 + 10), radius=radius, fill=(20, 20, 28, shadow_alpha))
    sh = sh.filter(ImageFilter.GaussianBlur(radius=blur))
    canvas.alpha_composite(sh)


def main() -> None:
    root = Path(__file__).resolve().parent.parent
    docs_dir = root / "docs"
    docs_dir.mkdir(parents=True, exist_ok=True)

    W, H = 1280, 680
    canvas = Image.new("RGBA", (W, H), (245, 245, 249, 255))

    # Subtle Apple warm-cool ambient gradient glow
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((-120, -140, 560, 480), fill=(255, 59, 48, 26))
    gd.ellipse((780, 220, 1420, 820), fill=(255, 59, 48, 20))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=90))
    canvas.alpha_composite(glow)

    logo = Image.open(root / "assets" / "logo-fullbleed.png").convert("RGBA")

    f_hero = font("segoeuib.ttf", 46)
    f_sub = font("segoeui.ttf", 21)
    f_pill = font("seguisb.ttf", 15)
    f_h2 = font("segoeuib.ttf", 22)
    f_h3 = font("seguisb.ttf", 17)
    f_body = font("segoeui.ttf", 15)
    f_small = font("segoeui.ttf", 13)
    f_cap = font("segoeuib.ttf", 12)
    f_big_letter = font("segoeuib.ttf", 26)
    f_btn = font("segoeuib.ttf", 16)

    # Left Hero Column
    draw = ImageDraw.Draw(canvas)
    icon_hero = logo.resize((92, 92), Image.LANCZOS)
    canvas.paste(icon_hero, (64, 72), icon_hero)

    draw.text((176, 74), "YangiLotin", font=f_hero, fill=(24, 24, 28, 255))
    draw.text((178, 130), "Yangi o‘zbek lotin alifbosi", font=f_sub, fill=(112, 112, 120, 255))

    # Platform pills
    pills = [
        ("macOS Universal", (255, 238, 237, 255), (215, 0, 21, 255)),
        ("Windows 10 / 11", (255, 238, 237, 255), (215, 0, 21, 255)),
        ("100% Bepul", (236, 236, 242, 255), (50, 50, 58, 255)),
    ]
    px = 64
    for text, bg, fg in pills:
        tw = draw.textbbox((0, 0), text, font=f_pill)[2]
        pw = tw + 28
        rounded_rect(draw, (px, 196, px + pw, 230), radius=17, fill=bg)
        draw.text((px + 14, 203), text, font=f_pill, fill=fg)
        px += pw + 10

    # Big 4-letter Showcase Card on Left
    card_left = (64, 260, 540, 420)
    draw_shadow_card(canvas, card_left, radius=24, shadow_alpha=24, blur=18)
    draw = ImageDraw.Draw(canvas)
    rounded_rect(draw, card_left, radius=24, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))

    pairs = [("o'", "ö"), ("g'", "ğ"), ("sh", "ş"), ("ch", "ç")]
    tile_w = 98
    tile_h = 114
    tx = 86
    for old_s, new_s in pairs:
        rounded_rect(draw, (tx, 283, tx + tile_w, 283 + tile_h), radius=18, fill=(255, 241, 240, 255))
        nb = draw.textbbox((0, 0), new_s, font=font("segoeuib.ttf", 40))
        nw = nb[2] - nb[0]
        draw.text((tx + (tile_w - nw) // 2, 294), new_s, font=font("segoeuib.ttf", 40), fill=(215, 0, 21, 255))
        ob = draw.textbbox((0, 0), old_s, font=f_h3)
        ow = ob[2] - ob[0]
        draw.text((tx + (tile_w - ow) // 2, 358), old_s, font=f_h3, fill=(130, 130, 138, 255))
        tx += tile_w + 13

    # Feature bullets below left card
    bullets = [
        "Istalgan oyna va dasturda ishlaydi (Telegram, Chrome, Word...)",
        "Tezkor tugma: Ctrl + Alt + L (Win) / Control + Option + L (Mac)",
        "Backspace orqali asl harfga bir zumda qaytarish (ş -> sh)",
        "Hech qanday matn saqlanmaydi va internetga yuborilmaydi",
    ]
    by = 452
    for b in bullets:
        draw.ellipse((68, by + 7, 78, by + 17), fill=(255, 59, 48, 255))
        draw.text((90, by), b, font=f_body, fill=(58, 58, 64, 255))
        by += 36

    # Right Side: Sleek iOS-style App Window Mockup
    win_box = (624, 52, 1216, 628)
    draw_shadow_card(canvas, win_box, radius=26, shadow_alpha=40, blur=26)
    draw = ImageDraw.Draw(canvas)
    rounded_rect(draw, win_box, radius=26, fill=(242, 242, 247, 255), outline=(224, 224, 232, 255))

    # macOS traffic light dots in titlebar
    for idx, col in enumerate([(255, 95, 86, 255), (255, 189, 46, 255), (39, 201, 63, 255)]):
        cx = 648 + idx * 22
        draw.ellipse((cx, 70, cx + 13, 83), fill=col)
    draw.text((878, 67), "YangiLotin", font=f_h3, fill=(60, 60, 66, 255))

    # Inside Window: Card 1 (Hero)
    c1 = (652, 106, 1188, 200)
    rounded_rect(draw, c1, radius=20, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    mini = logo.resize((62, 62), Image.LANCZOS)
    canvas.paste(mini, (670, 122), mini)
    draw = ImageDraw.Draw(canvas)
    draw.text((748, 124), "YangiLotin", font=f_h2, fill=(28, 28, 30, 255))
    draw.ellipse((748, 160, 758, 170), fill=(255, 59, 48, 255))
    draw.text((766, 155), "Yoqilgan • Eski lotinda yozing", font=f_body, fill=(142, 142, 147, 255))
    draw_switch(draw, 1110, 137, 56, 32, True)

    # Inside Window: Card 2 (4 letter tiles)
    c2 = (652, 216, 1188, 308)
    rounded_rect(draw, c2, radius=20, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    mw = 114
    mx = 668
    for old_s, new_s in pairs:
        rounded_rect(draw, (mx, 230, mx + mw, 294), radius=14, fill=(255, 240, 239, 255))
        nb = draw.textbbox((0, 0), new_s, font=f_big_letter)
        draw.text((mx + (mw - (nb[2] - nb[0])) // 2, 234), new_s, font=f_big_letter, fill=(215, 0, 21, 255))
        ob = draw.textbbox((0, 0), old_s, font=f_small)
        draw.text((mx + (mw - (ob[2] - ob[0])) // 2, 270), old_s, font=f_small, fill=(142, 142, 147, 255))
        mx += mw + 16

    # Inside Window: Card 3 (Live Test Input)
    c3 = (652, 324, 1188, 424)
    rounded_rect(draw, c3, radius=20, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    draw.text((672, 338), "SINAB KO‘RING", font=f_cap, fill=(142, 142, 147, 255))
    rounded_rect(draw, (670, 362, 1170, 408), radius=12, fill=(242, 242, 247, 255), outline=(255, 59, 48, 255), width=2)
    draw.text((686, 374), "şahar, özbek, ğoya, çoy|", font=f_h3, fill=(28, 28, 30, 255))

    # Inside Window: Card 4 (Settings Switches)
    c4 = (652, 440, 1188, 558)
    rounded_rect(draw, c4, radius=20, fill=(255, 255, 255, 255), outline=(232, 232, 238, 255))
    draw.text((672, 454), "Harfni orqaga qaytarish", font=f_h3, fill=(28, 28, 30, 255))
    draw.text((672, 478), "ş ni Backspace bosib sh ga qaytaradi", font=f_small, fill=(142, 142, 147, 255))
    draw_switch(draw, 1110, 459, 56, 32, True)
    draw.line((672, 504, 1168, 504), fill=(229, 229, 234, 255), width=1)
    draw.text((672, 520), "Tizim bilan birga ishga tushsin", font=f_h3, fill=(28, 28, 30, 255))
    draw_switch(draw, 1110, 514, 56, 32, True)

    # Inside Window: Bottom iOS Buttons
    rounded_rect(draw, (652, 572, 912, 614), radius=13, fill=(255, 240, 239, 255))
    gb = draw.textbbox((0, 0), "Qo‘llanma", font=f_btn)
    draw.text((652 + (260 - (gb[2] - gb[0])) // 2, 582), "Qo‘llanma", font=f_btn, fill=(215, 0, 21, 255))

    rounded_rect(draw, (926, 572, 1188, 614), radius=13, fill=(255, 59, 48, 255))
    cb = draw.textbbox((0, 0), "Yopish", font=f_btn)
    draw.text((926 + (262 - (cb[2] - cb[0])) // 2, 582), "Yopish", font=f_btn, fill=(255, 255, 255, 255))

    out = docs_dir / "preview.png"
    canvas.convert("RGB").save(out, format="PNG", optimize=True)
    print(f"Saved {out} ({out.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
