"""Generate authentic 598x842 portrait Ancient Card artwork for the 8 BindingOfTheSpire Ancient cards.

Matches STS2's exact %AncientPortrait rect in scenes/cards/card.tscn:
  offset (-153, -215) to (+445, +627) -> 598 x 842 (scale 0.5 -> 299 x 421, aspect 0.7102).
Keeps each original Isaac pixel icon crisp (NEAREST upscale) inside the unobstructed hero zone
above AncientTextBg (y = 386..792) and below AncientBanner (y = 16..182).
"""

from __future__ import annotations

import math
import pathlib
import random
from dataclasses import dataclass

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = pathlib.Path(__file__).resolve().parent.parent
RELICS_DIR = ROOT / "assets" / "images" / "relics"
CARDS_DIR = ROOT / "assets" / "images" / "cards"

W, H = 598, 842
CX = W // 2       # 299
CY = 272          # hero zone center (between AncientBanner bottom ~135 and AncientTextBg top ~386)


@dataclass(frozen=True)
class CardTheme:
    card_file: str
    icon_file: str
    seed: int
    bg_top: tuple[int, int, int]
    bg_mid: tuple[int, int, int]
    bg_bot: tuple[int, int, int]
    glow_core: tuple[int, int, int]
    glow_outer: tuple[int, int, int]
    accent: tuple[int, int, int]
    accent_bright: tuple[int, int, int]
    motif: str          # sigil, slash, womb, toxic, bomb, laser, tesla, holy
    icon_max_px: int = 216
    icon_dy: int = 0


THEMES: list[CardTheme] = [
    CardTheme(
        card_file="brimstone.png",
        icon_file="brimstone_relic.png",
        seed=666,
        bg_top=(38, 6, 12),
        bg_mid=(78, 10, 18),
        bg_bot=(12, 4, 8),
        glow_core=(255, 72, 44),
        glow_outer=(165, 16, 24),
        accent=(235, 58, 42),
        accent_bright=(255, 196, 118),
        motif="sigil",
        icon_max_px=212,
    ),
    CardTheme(
        card_file="moms_knife.png",
        icon_file="moms_knife.png",
        seed=114,
        bg_top=(28, 8, 14),
        bg_mid=(64, 14, 24),
        bg_bot=(10, 5, 8),
        glow_core=(255, 195, 190),
        glow_outer=(150, 22, 34),
        accent=(218, 48, 62),
        accent_bright=(245, 240, 245),
        motif="slash",
        icon_max_px=222,
    ),
    CardTheme(
        card_file="c_section_card.png",
        icon_file="c_section.png",
        seed=678,
        bg_top=(34, 8, 16),
        bg_mid=(74, 18, 30),
        bg_bot=(14, 5, 10),
        glow_core=(255, 162, 168),
        glow_outer=(168, 36, 56),
        accent=(235, 96, 112),
        accent_bright=(255, 222, 200),
        motif="womb",
        icon_max_px=214,
    ),
    CardTheme(
        card_file="ipecac_card.png",
        icon_file="ipecac.png",
        seed=149,
        bg_top=(8, 28, 12),
        bg_mid=(22, 66, 24),
        bg_bot=(6, 14, 8),
        glow_core=(148, 255, 112),
        glow_outer=(42, 148, 46),
        accent=(98, 225, 78),
        accent_bright=(220, 255, 160),
        motif="toxic",
        icon_max_px=212,
    ),
    CardTheme(
        card_file="dr_fetus_card.png",
        icon_file="dr_fetus.png",
        seed=52,
        bg_top=(32, 18, 8),
        bg_mid=(76, 40, 14),
        bg_bot=(12, 8, 5),
        glow_core=(255, 198, 92),
        glow_outer=(176, 78, 18),
        accent=(242, 148, 52),
        accent_bright=(255, 238, 178),
        motif="bomb",
        icon_max_px=212,
    ),
    CardTheme(
        card_file="epic_fetus_card.png",
        icon_file="epic_fetus.png",
        seed=168,
        bg_top=(36, 8, 8),
        bg_mid=(84, 18, 14),
        bg_bot=(12, 5, 5),
        glow_core=(255, 118, 64),
        glow_outer=(192, 28, 22),
        accent=(245, 72, 48),
        accent_bright=(255, 224, 152),
        motif="bomb",
        icon_max_px=216,
    ),
    CardTheme(
        card_file="technology_card.png",
        icon_file="technology.png",
        seed=68,
        bg_top=(26, 6, 10),
        bg_mid=(68, 12, 22),
        bg_bot=(10, 4, 8),
        glow_core=(255, 86, 86),
        glow_outer=(165, 20, 32),
        accent=(245, 64, 72),
        accent_bright=(255, 210, 205),
        motif="laser",
        icon_max_px=216,
    ),
    CardTheme(
        card_file="tech_x_card.png",
        icon_file="tech_x.png",
        seed=395,
        bg_top=(6, 18, 34),
        bg_mid=(14, 52, 86),
        bg_bot=(5, 10, 20),
        glow_core=(118, 232, 255),
        glow_outer=(24, 118, 198),
        accent=(68, 198, 248),
        accent_bright=(218, 250, 255),
        motif="tesla",
        icon_max_px=216,
    ),
    CardTheme(
        card_file="spirit_sword_card.png",
        icon_file="spirit_sword.png",
        seed=579,
        bg_top=(26, 20, 8),
        bg_mid=(72, 54, 18),
        bg_bot=(14, 10, 5),
        glow_core=(255, 240, 168),
        glow_outer=(188, 142, 42),
        accent=(238, 196, 88),
        accent_bright=(255, 252, 222),
        motif="holy",
        icon_max_px=222,
    ),
]


def make_atmosphere_bg(t: CardTheme) -> Image.Image:
    """Rich vertical + radial atmospheric background with subtle grain."""
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    yn = yy / (H - 1)

    # Smooth 3-stop vertical gradient (peaks around hero center)
    mid_y = CY / H
    rgb = np.zeros((H, W, 3), dtype=np.float32)
    top_mask = yn <= mid_y
    f_top = np.clip(yn / max(mid_y, 1e-4), 0.0, 1.0)[..., None]
    f_bot = np.clip((yn - mid_y) / max(1.0 - mid_y, 1e-4), 0.0, 1.0)[..., None]
    c_top = np.array(t.bg_top, dtype=np.float32)
    c_mid = np.array(t.bg_mid, dtype=np.float32)
    c_bot = np.array(t.bg_bot, dtype=np.float32)
    rgb = np.where(top_mask[..., None], c_top * (1 - f_top) + c_mid * f_top, c_mid * (1 - f_bot) + c_bot * f_bot)

    # Elliptical hero aura
    dx = (xx - CX) / 260.0
    dy = (yy - CY) / 260.0
    r = np.sqrt(dx * dx + dy * dy)
    outer_glow = np.exp(-r * r * 1.45)[..., None]
    core_glow = np.exp(-r * r * 5.2)[..., None]
    rgb += outer_glow * np.array(t.glow_outer, dtype=np.float32) * 0.62
    rgb += core_glow * np.array(t.glow_core, dtype=np.float32) * 0.42

    # Soft vignette toward card edges
    vx = (xx - W * 0.5) / (W * 0.55)
    vy = (yy - H * 0.46) / (H * 0.58)
    vig = np.clip(1.0 - 0.52 * (vx * vx + vy * vy) ** 1.3, 0.25, 1.0)[..., None]
    rgb *= vig

    # Fine parchment/stone noise for depth
    rng = np.random.default_rng(t.seed)
    grain = rng.normal(0.0, 3.2, (H, W, 1)).astype(np.float32)
    rgb = np.clip(rgb + grain, 0, 255).astype(np.uint8)
    rgba = np.dstack([rgb, np.full((H, W), 255, dtype=np.uint8)])
    return Image.fromarray(rgba, mode="RGBA")


def draw_god_rays(base: Image.Image, t: CardTheme) -> None:
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    rng = random.Random(t.seed + 17)
    num_rays = 16 if t.motif in ("holy", "sigil", "tesla") else 12
    for i in range(num_rays):
        angle = (2 * math.pi * i / num_rays) + rng.uniform(-0.08, 0.08)
        spread = rng.uniform(0.045, 0.11)
        length = rng.uniform(250, 470)
        p1 = (CX + math.cos(angle - spread) * length, CY + math.sin(angle - spread) * length)
        p2 = (CX + math.cos(angle + spread) * length, CY + math.sin(angle + spread) * length)
        alpha = rng.randint(18, 38)
        d.polygon([(CX, CY), p1, p2], fill=(*t.glow_core, alpha))
    overlay = overlay.filter(ImageFilter.GaussianBlur(radius=9))
    base.alpha_composite(overlay)


def draw_arcane_rings(base: Image.Image, t: CardTheme) -> None:
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)

    # Concentric ancient rings around hero zone
    for radius, width, alpha, col in [
        (188, 2, 115, t.accent),
        (172, 1, 75, t.accent_bright),
        (146, 3, 130, t.accent),
        (124, 1, 65, t.accent_bright),
    ]:
        d.ellipse((CX - radius, CY - radius, CX + radius, CY + radius), outline=(*col, alpha), width=width)

    # Radial tick marks around outer ring
    for i in range(48):
        ang = 2 * math.pi * i / 48
        r0 = 172 if i % 4 == 0 else 179
        r1 = 195 if i % 4 == 0 else 187
        w = 2 if i % 4 == 0 else 1
        a = 155 if i % 4 == 0 else 75
        d.line(
            (CX + math.cos(ang) * r0, CY + math.sin(ang) * r0,
             CX + math.cos(ang) * r1, CY + math.sin(ang) * r1),
            fill=(*t.accent_bright, a),
            width=w,
        )

    # Cardinal diamonds on outer ring
    for ang in (0, math.pi / 2, math.pi, 3 * math.pi / 2):
        px = CX + math.cos(ang) * 188
        py = CY + math.sin(ang) * 188
        s = 8
        d.polygon([(px, py - s), (px + s, py), (px, py + s), (px - s, py)], fill=(*t.accent_bright, 190))

    # Motif-specific geometry
    if t.motif == "sigil":
        # Brimstone blood-cross & rising pillar behind icon
        pillar = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        pd = ImageDraw.Draw(pillar)
        pd.rectangle((CX - 28, 0, CX + 28, H), fill=(*t.glow_core, 28))
        pd.line((CX, 95, CX, H - 60), fill=(*t.accent_bright, 85), width=2)
        for dy in (-48, 0):
            pd.line((CX - 175, CY + dy, CX + 175, CY + dy), fill=(*t.accent, 65), width=2)
        pillar = pillar.filter(ImageFilter.GaussianBlur(radius=4))
        base.alpha_composite(pillar)
    elif t.motif == "slash":
        # Diagonal crimson slash arcs
        s_img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        sd = ImageDraw.Draw(s_img)
        for off, w, a in [(-12, 8, 95), (14, 4, 130), (36, 2, 70)]:
            sd.line((CX - 210 + off, CY + 190, CX + 205 + off, CY - 190), fill=(*t.accent_bright, a), width=w)
        s_img = s_img.filter(ImageFilter.GaussianBlur(radius=2.5))
        base.alpha_composite(s_img)
    elif t.motif == "womb":
        # Soft pulsing concentric membrane rings
        for r in (98, 162, 224):
            d.ellipse((CX - r, CY - r, CX + r, CY + r), outline=(*t.glow_core, 55), width=4)
    elif t.motif == "toxic":
        # Subtle acid drips / bubbles rising
        rng = random.Random(t.seed + 5)
        for _ in range(18):
            bx = CX + rng.randint(-190, 190)
            by = CY + rng.randint(-150, 220)
            br = rng.randint(5, 18)
            d.ellipse((bx - br, by - br, bx + br, by + br), outline=(*t.accent_bright, 95), width=2)
            d.ellipse((bx - br // 3, by - br // 2, bx, by - br // 6), fill=(*t.accent_bright, 110))
    elif t.motif == "bomb":
        # Radial blast shockwave arcs
        for r in (108, 158, 210):
            d.arc((CX - r, CY - r, CX + r, CY + r), start=-150, end=-30, fill=(*t.accent_bright, 95), width=3)
            d.arc((CX - r, CY - r, CX + r, CY + r), start=30, end=150, fill=(*t.accent, 80), width=2)
    elif t.motif == "laser":
        # Precision horizontal laser + crosshair ticks
        d.line((20, CY, W - 20, CY), fill=(*t.accent_bright, 110), width=3)
        d.line((CX, 95, CX, CY + 240), fill=(*t.accent, 65), width=1)
        for gx in range(58, W - 40, 48):
            d.line((gx, CY - 14, gx, CY + 14), fill=(*t.accent_bright, 70), width=1)
    elif t.motif == "tesla":
        # Jagged electric ring bolts
        rng = random.Random(t.seed + 99)
        for ring_r in (152, 188):
            pts = []
            for i in range(60):
                ang = 2 * math.pi * i / 60
                rr = ring_r + rng.uniform(-9, 9)
                pts.append((CX + math.cos(ang) * rr, CY + math.sin(ang) * rr))
            pts.append(pts[0])
            d.line(pts, fill=(*t.accent_bright, 130), width=2)
    elif t.motif == "holy":
        # 8-point celestial star behind blade
        for k in range(8):
            ang = k * math.pi / 4
            r_len = 225 if k % 2 == 0 else 160
            d.line((CX, CY, CX + math.cos(ang) * r_len, CY + math.sin(ang) * r_len),
                   fill=(*t.accent_bright, 105), width=3 if k % 2 == 0 else 2)

    glow = overlay.filter(ImageFilter.GaussianBlur(radius=4.5))
    base.alpha_composite(glow)
    base.alpha_composite(overlay)


def draw_lower_continuity(base: Image.Image, t: CardTheme) -> None:
    """Subtle dark decorative motif extending behind AncientTextBg so bottom half feels intentional."""
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)

    # Lower diamond emblem centered behind text box
    cy_bot = 605
    for s, a in [(155, 42), (118, 34), (78, 28)]:
        d.polygon([(CX, cy_bot - s), (CX + s, cy_bot), (CX, cy_bot + s), (CX - s, cy_bot)],
                  outline=(*t.accent, a), width=2)

    # Vertical center spine connecting upper halo to lower crest
    d.line((CX, 405, CX, 770), fill=(*t.accent, 36), width=2)
    d.line((88, 412, W - 88, 412), fill=(*t.accent_bright, 72), width=1)
    d.line((130, 772, W - 130, 772), fill=(*t.accent, 52), width=1)

    # Soft dark fade over lower half so card text remains ultra-legible
    fade = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(fade)
    for y in range(375, H):
        prog = (y - 375) / max(1, H - 375)
        alpha = int(min(115, prog * 135))
        fd.line((0, y, W, y), fill=(0, 0, 0, alpha))

    base.alpha_composite(fade)
    base.alpha_composite(overlay)


def draw_particles(base: Image.Image, t: CardTheme) -> None:
    rng = random.Random(t.seed + 2025)
    soft = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(soft)
    sharp = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    hd = ImageDraw.Draw(sharp)

    for _ in range(52):
        px = rng.uniform(36, W - 36)
        py = rng.uniform(70, H - 70)
        # Keep particles sparser in text area
        if py > 430 and rng.random() < 0.45:
            continue
        r = rng.uniform(1.5, 4.8)
        col = t.accent_bright if rng.random() < 0.55 else t.glow_core
        a = rng.randint(110, 225)
        sd.ellipse((px - r * 2.1, py - r * 2.1, px + r * 2.1, py + r * 2.1), fill=(*col, a // 3))
        hd.ellipse((px - r * 0.65, py - r * 0.65, px + r * 0.65, py + r * 0.65), fill=(*col, a))

    soft = soft.filter(ImageFilter.GaussianBlur(radius=3))
    base.alpha_composite(soft)
    base.alpha_composite(sharp)


def draw_frame(base: Image.Image, t: CardTheme) -> None:
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(overlay)
    # Double inner hairline border echoing ancient card elegance
    d.rectangle((20, 20, W - 21, H - 21), outline=(*t.accent, 115), width=2)
    d.rectangle((28, 28, W - 29, H - 29), outline=(*t.accent_bright, 62), width=1)
    # Corner accents
    for cx0, cy0, sx, sy in [(28, 28, 1, 1), (W - 29, 28, -1, 1), (28, H - 29, 1, -1), (W - 29, H - 29, -1, -1)]:
        d.line((cx0, cy0 + sy * 28, cx0 + sx * 28, cy0), fill=(*t.accent_bright, 145), width=2)
        d.ellipse((cx0 + sx * 8 - 3, cy0 + sy * 8 - 3, cx0 + sx * 8 + 3, cy0 + sy * 8 + 3), fill=(*t.accent_bright, 165))
    base.alpha_composite(overlay)


def place_pixel_icon(base: Image.Image, t: CardTheme) -> None:
    icon_path = RELICS_DIR / t.icon_file
    icon = Image.open(icon_path).convert("RGBA")
    bbox = icon.getbbox()
    if bbox:
        icon = icon.crop(bbox)

    # Scale cleanly with NEAREST so Isaac pixel art stays razor-sharp
    iw, ih = icon.size
    scale = t.icon_max_px / max(iw, ih)
    nw = max(1, int(round(iw * scale)))
    nh = max(1, int(round(ih * scale)))
    icon_big = icon.resize((nw, nh), Image.NEAREST)

    ix = (W - nw) // 2
    iy = CY - nh // 2 + t.icon_dy

    alpha = icon_big.split()[3]

    # 1) Grounded colored backlight halo directly behind silhouette
    halo = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    halo_fill = Image.new("RGBA", (nw, nh), (*t.glow_core, 195))
    halo.paste(halo_fill, (ix, iy), alpha)
    halo = halo.filter(ImageFilter.GaussianBlur(radius=22))
    base.alpha_composite(halo)

    # 2) Tight bright rim glow
    rim = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rim_fill = Image.new("RGBA", (nw, nh), (*t.accent_bright, 170))
    rim.paste(rim_fill, (ix, iy), alpha)
    rim = rim.filter(ImageFilter.GaussianBlur(radius=6))
    base.alpha_composite(rim)

    # 3) Hard depth drop shadow (gives physical floating elevation above the sigil)
    shadow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    shadow_fill = Image.new("RGBA", (nw, nh), (0, 0, 0, 195))
    shadow.paste(shadow_fill, (ix + 8, iy + 14), alpha)
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=8))
    base.alpha_composite(shadow)

    # 4) Crisp Isaac pixel icon itself
    base.alpha_composite(icon_big, (ix, iy))


def generate_card(t: CardTheme) -> pathlib.Path:
    img = make_atmosphere_bg(t)
    draw_god_rays(img, t)
    draw_arcane_rings(img, t)
    draw_lower_continuity(img, t)
    draw_particles(img, t)
    place_pixel_icon(img, t)
    draw_frame(img, t)
    out = CARDS_DIR / t.card_file
    img.save(out, format="PNG", optimize=True)
    return out


def main() -> None:
    CARDS_DIR.mkdir(parents=True, exist_ok=True)
    for t in THEMES:
        out = generate_card(t)
        im = Image.open(out)
        print(f"[ancient-art] {out.name:<24} {im.size[0]}x{im.size[1]} ratio={im.size[0]/im.size[1]:.4f}")


if __name__ == "__main__":
    main()
