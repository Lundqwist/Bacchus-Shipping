"""Builds the site's images from design/storefront-open-original.webp and design/interior-original.webp.

Run from the repository root:  python design/make-assets.py   (needs Pillow)

Writes into client/public:
  images/storefront-{1376,800}.{webp,jpg}   landing picture, compressed
  images/interior-{1376,800}.{webp,jpg}     site background (shop interior)
  og-image.jpg                              1200x630 social preview
  favicon.ico, favicon.svg, logo192.png, logo512.png, apple-touch-icon.png
  images/products/<slug>.svg                one drawn bottle per seeded product
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

# Pillow (imported as PIL) is a library for opening, changing and saving pictures.

# Folders. __file__ is this script; .parent.parent is the repository root.
ROOT = Path(__file__).resolve().parent.parent
PUBLIC = ROOT / "client" / "public"
IMAGES = PUBLIC / "images"
PRODUCTS = IMAGES / "products"
# The site's colours as (red, green, blue), each 0-255.
NAVY = (20, 33, 61)
GOLD = (212, 175, 55)
FONT_DIR = Path("C:/Windows/Fonts")


def font(name, size):
    """Loads a font at the given size: the Windows font, a Linux font, or Pillow's plain built-in font."""
    for candidate in (FONT_DIR / name, Path("/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf")):
        if candidate.exists():
            return ImageFont.truetype(str(candidate), size)
    return ImageFont.load_default()


def storefront():
    """The landing page picture in two sizes and two formats, plus the social preview image."""
    IMAGES.mkdir(parents=True, exist_ok=True)
    original = Image.open(ROOT / "design" / "storefront-open-original.webp").convert("RGB")
    for width in (1376, 800):
        # Resize keeping the same shape (height scaled by the same amount as the width).
        im = original if width == original.width else original.resize((width, round(original.height * width / original.width)), Image.LANCZOS)
        im.save(IMAGES / f"storefront-{width}.webp", "WEBP", quality=78, method=6)
        im.save(IMAGES / f"storefront-{width}.jpg", "JPEG", quality=78, optimize=True, progressive=True)

    # Social preview: 1200x630 with a tagline band at the bottom.
    og = original.resize((1200, round(original.height * 1200 / original.width)), Image.LANCZOS)
    og = og.crop((0, 10, 1200, 640))
    # A see-through layer with a dark band that fades out upwards, so the text below is readable.
    # RGBA = red, green, blue and alpha (how see-through: 0 = invisible, 255 = solid).
    band = Image.new("RGBA", og.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(band)
    for i in range(170):
        d.line([(0, 630 - i), (1200, 630 - i)], fill=(12, 20, 40, int(230 * (1 - i / 170))))
    og = Image.alpha_composite(og.convert("RGBA"), band).convert("RGB")
    d = ImageDraw.Draw(og)
    tagline = "Wines, beers & spirits delivered to your door"
    f = font("georgiab.ttf", 46)
    # Measure the text so it can be centred.
    w = d.textlength(tagline, font=f)
    d.text(((1200 - w) / 2, 548), tagline, font=f, fill=GOLD)
    og.save(PUBLIC / "og-image.jpg", "JPEG", quality=80, optimize=True, progressive=True)


def interior():
    """Shop interior behind every page except the landing page. It sits under a cream veil,
    so fine detail is invisible: a softer, smaller file is enough."""
    original = Image.open(ROOT / "design" / "interior-original.webp").convert("RGB")
    for width in (1376, 800):
        im = original if width == original.width else original.resize((width, round(original.height * width / original.width)), Image.LANCZOS)
        im = im.filter(ImageFilter.GaussianBlur(1.2))
        im.save(IMAGES / f"interior-{width}.webp", "WEBP", quality=62, method=6)
        im.save(IMAGES / f"interior-{width}.jpg", "JPEG", quality=65, optimize=True, progressive=True)


def icons():
    """The site icons: a gold "B" on a navy rounded square, in every size browsers and phones ask for."""
    size = 512
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, size - 1, size - 1], radius=96, fill=NAVY)
    d.rounded_rectangle([28, 28, size - 29, size - 29], radius=74, outline=GOLD, width=10)
    f = font("georgiab.ttf", 330)
    # textbbox gives the letter's box (left, top, right, bottom), used to put the "B" exactly in the middle.
    box = d.textbbox((0, 0), "B", font=f)
    d.text(((size - (box[2] - box[0])) / 2 - box[0], (size - (box[3] - box[1])) / 2 - box[1]), "B", font=f, fill=GOLD)
    im.save(PUBLIC / "logo512.png", optimize=True)
    im.resize((192, 192), Image.LANCZOS).save(PUBLIC / "logo192.png", optimize=True)
    # Apple touch icons can't be transparent.
    touch = Image.new("RGB", (180, 180), NAVY)
    touch.paste(im.resize((180, 180), Image.LANCZOS), (0, 0), im.resize((180, 180), Image.LANCZOS))
    touch.save(PUBLIC / "apple-touch-icon.png", optimize=True)
    im.save(PUBLIC / "favicon.ico", sizes=[(16, 16), (32, 32), (48, 48)])
    # The same icon as an SVG (a drawing described in text), which stays sharp at any size.
    (PUBLIC / "favicon.svg").write_text(
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">'
        '<rect width="64" height="64" rx="12" fill="#14213d"/>'
        '<rect x="3.5" y="3.5" width="57" height="57" rx="9" fill="none" stroke="#d4af37" stroke-width="1.5"/>'
        '<text x="32" y="46" text-anchor="middle" font-family="Georgia,serif" font-weight="bold" font-size="40" fill="#d4af37">B</text>'
        "</svg>\n",
        encoding="utf-8",
    )


# Drawn bottle pictures for the made-up drinks of the first version (server/Models/SeedData.cs).
# slug, shape, glass colour, label colour, label text colour, two label lines
PRODUCT_ART = [
    ("lantern-lane-pale-ale", "beer", "#7a4a12", "#f4e4bc", "#5b3a0e", "LANTERN LANE", "Pale Ale"),
    ("cobblestone-porter", "beer", "#2b1a0e", "#1f2937", "#e5c07b", "COBBLESTONE", "Porter"),
    ("snowfall-christmas-ale", "beer", "#5a2d0c", "#9b1c1c", "#fde8e8", "SNOWFALL", "Christmas Ale"),
    ("harbour-lager", "can", "#9ca3af", "#1e3a5f", "#f8fafc", "HARBOUR", "Lager"),
    ("old-mill-wheat-beer", "beer", "#8a5a1a", "#fef3c7", "#78350f", "OLD MILL", "Wheat Beer"),
    ("foggy-quay-ipa", "can", "#9ca3af", "#0f766e", "#ecfeff", "FOGGY QUAY", "IPA"),
    ("chateau-bellerive-bordeaux", "wine", "#1f2a1a", "#f5f0e1", "#5b1a1a", "CHÂTEAU", "Bellerive"),
    ("riverside-riesling", "wine-tall", "#5c7a3a", "#ffffff", "#1e3a5f", "RIVERSIDE", "Riesling"),
    ("montebello-prosecco", "sparkling", "#24402a", "#f8f1dc", "#7c5a12", "MONTEBELLO", "Prosecco"),
    ("casa-del-sol-rioja-reserva", "wine", "#2a1a14", "#7f1d1d", "#fcd34d", "CASA DEL SOL", "Rioja Reserva"),
    ("provence-rose", "wine-tall", "#f2a7a0", "#ffffff", "#9d174d", "PROVENCE", "Rosé"),
    ("winter-glogg", "wine", "#3b0d0d", "#14532d", "#fde68a", "WINTER", "Glögg"),
    ("orchard-gate-dry-cider", "beer", "#b7791f", "#ecfccb", "#3f6212", "ORCHARD GATE", "Dry Cider"),
    ("pear-elderflower-cider", "beer", "#a3a33a", "#f0fdf4", "#166534", "PEAR &", "Elderflower"),
    ("bramble-berry-cider", "can", "#9ca3af", "#831843", "#fce7f3", "BRAMBLE", "Berry Cider"),
    ("highland-ember-12", "squat", "#b45309", "#f5ecd7", "#7c2d12", "HIGHLAND EMBER", "12 Year Malt"),
    ("copper-still-gin", "tall", "#cfe8e4", "#b45309", "#fff7ed", "COPPER STILL", "London Dry Gin"),
    ("nordic-frost-vodka", "tall", "#e8f1f8", "#ffffff", "#1e3a8a", "NORDIC FROST", "Vodka"),
    ("captains-reserve-rum", "squat", "#5a2a0a", "#1c1917", "#d4af37", "CAPTAIN'S", "Reserve Rum"),
    ("christmas-aquavit", "tall", "#f3efe0", "#b91c1c", "#fef2f2", "GRANDMOTHER'S", "Aquavit"),
    ("old-bacchus-vsop", "squat", "#92400e", "#14213d", "#d4af37", "OLD BACCHUS", "VSOP Cognac"),
    ("lantern-lane-alcohol-free", "beer", "#7a4a12", "#dbeafe", "#1e3a8a", "LANTERN LANE", "Alcohol-free"),
    ("winter-spice-soda", "small", "#3b1f0e", "#b91c1c", "#fef3c7", "WINTER", "Spice Soda"),
    ("premium-tonic-water", "small", "#d1e7e2", "#0f172a", "#e2e8f0", "PREMIUM", "Tonic Water"),
    ("fiery-ginger-beer", "small", "#c2853a", "#ea580c", "#fff7ed", "FIERY", "Ginger Beer"),
    ("alcohol-free-sparkling", "sparkling", "#3a5a2a", "#e0f2fe", "#0c4a6e", "SPARKLING", "Alcohol-free"),
]

# neck width, neck height, body width, body height, shoulder height
SHAPES = {
    "beer": (26, 70, 70, 170, 60),
    "wine": (26, 80, 84, 190, 30),
    "wine-tall": (24, 95, 74, 180, 55),
    "sparkling": (30, 70, 92, 185, 55),
    "tall": (30, 50, 82, 220, 25),
    "squat": (34, 45, 120, 170, 40),
    "small": (22, 50, 56, 120, 50),
}


def esc(text):
    """Makes text safe to put inside SVG/XML ("&" has to be written as "&amp;", and so on)."""
    return text.replace("&", "&amp;").replace("<", "&lt;").replace("'", "&#39;")


def bottle_svg(slug, shape, glass, label, ink, line1, line2):
    """Draws one bottle (or can) as SVG text on a 300x400 card. The pieces are collected in `parts`
    and joined at the end. Coordinates are in pixels from the top-left corner."""
    bottom = 368
    parts = []
    if shape == "can":
        # A can: a rounded rectangle with a grey rim on top.
        x0, x1, top = 95, 205, 120
        parts.append(f'<rect x="{x0}" y="{top}" width="{x1 - x0}" height="{bottom - top}" rx="14" fill="{glass}"/>')
        parts.append(f'<rect x="{x0 + 6}" y="{top - 8}" width="{x1 - x0 - 12}" height="14" rx="6" fill="#d1d5db"/>')
        label_y, label_h, label_x0, label_x1 = top + 28, bottom - top - 56, x0, x1
    else:
        # A bottle: work out the left/right edges of the body (x0, x1) and neck (nx0, nx1), centred on x = 150,
        # and the tops of the body (bt), shoulder (st) and neck (nt).
        nw, nh, bw, bh, sh = SHAPES[shape]
        x0, x1, nx0, nx1 = 150 - bw / 2, 150 + bw / 2, 150 - nw / 2, 150 + nw / 2
        bt = bottom - bh
        st = bt - sh
        nt = st - nh
        # The outline as an SVG path: M = move to, L = line to, C = curve (the shoulders), Q = rounded corner, Z = close.
        path = (
            f"M{nx0},{nt} L{nx1},{nt} L{nx1},{st} "
            f"C{nx1},{st + sh * 0.55} {x1},{bt - sh * 0.35} {x1},{bt} "
            f"L{x1},{bottom - 12} Q{x1},{bottom} {x1 - 12},{bottom} L{x0 + 12},{bottom} Q{x0},{bottom} {x0},{bottom - 12} "
            f"L{x0},{bt} C{x0},{bt - sh * 0.35} {nx0},{st + sh * 0.55} {nx0},{st} Z"
        )
        parts.append(f'<path d="{path}" fill="{glass}"/>')
        # The cap: gold foil for sparkling wine and squat spirit bottles, dark grey otherwise.
        cap ="#d4af37" if shape in ("sparkling", "squat") else "#374151"
        cap_h = 34 if shape == "sparkling" else 16
        parts.append(f'<rect x="{nx0 - 2}" y="{nt - 4}" width="{nw + 4}" height="{cap_h}" rx="3" fill="{cap}"/>')
        label_h = min(bh * 0.55, 110)
        label_y = bt + (bh - label_h) / 2
        label_x0, label_x1 = x0, x1
    # The label: a filled rectangle with a thin frame inside it, and two lines of text.
    lw = label_x1 - label_x0
    parts.append(f'<rect x="{label_x0}" y="{label_y:.1f}" width="{lw}" height="{label_h:.1f}" fill="{label}"/>')
    parts.append(f'<rect x="{label_x0 + 4}" y="{label_y + 4:.1f}" width="{lw - 8}" height="{label_h - 8:.1f}" fill="none" stroke="{ink}" stroke-opacity=".45"/>')
    # Average glyph width: ~0.74 em for bold Georgia capitals, ~0.5 em for italic lower case.
    size1 = min(15, (lw - 12) / (max(len(line1), 1) * 0.74))
    size2 = min(16, (lw - 12) / (max(len(line2), 1) * 0.5))
    cy = label_y + label_h / 2
    parts.append(f'<text x="150" y="{cy - 4:.1f}" text-anchor="middle" font-family="Georgia,serif" font-weight="bold" font-size="{size1:.1f}" fill="{ink}">{esc(line1)}</text>')
    parts.append(f'<text x="150" y="{cy + size2 + 2:.1f}" text-anchor="middle" font-family="Georgia,serif" font-style="italic" font-size="{size2:.1f}" fill="{ink}">{esc(line2)}</text>')
    # Highlight down the glass.
    parts.append('<rect x="120" y="150" width="6" height="190" rx="3" fill="#fff" opacity=".18"/>')
    # The whole picture: a soft cream background, a shadow under the bottle, then the bottle parts.
    return (
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 300 400">'
        '<defs><radialGradient id="g" cx="50%" cy="38%" r="70%"><stop offset="0" stop-color="#fff7e0"/><stop offset="1" stop-color="#e9d8b4"/></radialGradient></defs>'
        '<rect width="300" height="400" fill="url(#g)"/>'
        '<ellipse cx="150" cy="372" rx="80" ry="8" fill="#000" opacity=".12"/>'
        + "".join(parts)
        + "</svg>\n"
    )


def products():
    """Writes one SVG file per drink in PRODUCT_ART, plus the placeholder picture."""
    PRODUCTS.mkdir(parents=True, exist_ok=True)
    for slug, shape, glass, label, ink, line1, line2 in PRODUCT_ART:
        (PRODUCTS / f"{slug}.svg").write_text(bottle_svg(slug, shape, glass, label, ink, line1, line2), encoding="utf-8")
    # Fallback for products staff add without their own picture.
    (PRODUCTS / "placeholder.svg").write_text(bottle_svg("placeholder", "wine", "#6b7280", "#f3f4f6", "#374151", "BACCHUS", "Shipping"), encoding="utf-8")


# Runs when the file is started as a script: make everything, then list every picture with its file size.
if __name__ == "__main__":
    storefront()
    interior()
    icons()
    products()
    for p in sorted(PUBLIC.rglob("*")):
        if p.is_file() and p.suffix in (".webp", ".jpg", ".png", ".ico", ".svg"):
            print(f"{p.relative_to(PUBLIC)}  {p.stat().st_size // 1024} KB" if p.stat().st_size > 4096 else f"{p.relative_to(PUBLIC)}  {p.stat().st_size} B")
