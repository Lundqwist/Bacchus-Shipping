"""One-time import of real drinks from Open Food Facts into the shop's seed data.

Run from the repository root:   python scripts/import-openfoodfacts.py   (needs Pillow)
    --refresh   fetch everything again instead of using the cache in scripts/.openfoodfacts-cache

What it does:
  1. Finds drinks sold in Sweden (beer, wine, cider, spirits, alcohol-free) with Open Food Facts' search
     (search.openfoodfacts.org), then reads each product from the product API (world.openfoodfacts.org).
  2. Keeps only products with a name, a front photo, a volume in ml and (for alcohol) an alcohol percentage.
  3. Writes server/Data/openfoodfacts-products.json, which SeedData turns into products (ids 6001 and up), and
     client/public/images/products/off/<barcode>.jpg: the front photo fitted onto a 300x400 cream card.

Open Food Facts has no prices for drinks in Sweden, so the price is a made-up demo price in SEK worked out from the
category, volume and alcohol content (see demo_price). Stock is made up too.

Licences: product data is ODbL, photos are CC BY-SA. The product page credits Open Food Facts and the photographer
and links to the product's Open Food Facts page; keep that credit if the pages change.
"""
import argparse
import hashlib
import html
import io
import json
import re
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

from PIL import Image

# Folders and files. __file__ is this script; .parent.parent is the repository root.
# The "/" operator on Path objects joins folder names: ROOT / "scripts" = <root>/scripts.
ROOT = Path(__file__).resolve().parent.parent
CACHE = ROOT / "scripts" / ".openfoodfacts-cache"
OUT_JSON = ROOT / "server" / "Data" / "openfoodfacts-products.json"
OUT_IMAGES = ROOT / "client" / "public" / "images" / "products" / "off"
# Open Food Facts asks programs to say who they are in the User-Agent header.
USER_AGENT = "BacchusShippingSchoolProject/1.0 (school project; one-time import)"
# The background colour of the photo cards (red, green, blue), the site's cream colour.
CREAM = (251, 247, 238)
# The first product id; the made-up drinks of the first version use ids below this.
FIRST_ID = 6001

# Shop category id -> searches (Open Food Facts category tag, how many to keep).
# Each search takes products sold in Sweden first, then the most scanned ones anywhere (few wines and spirits on
# Open Food Facts are marked as sold in Sweden). More searches give more variety in a category.
PLAN = {
    1: [("en:lagers", 6), ("en:pilsners", 2), ("en:pale-ales", 4), ("en:stouts", 2), ("en:porters", 1),
        ("en:wheat-beers", 2), ("en:christmas-beers", 2), ("en:beers", 3)],
    2: [("en:red-wines", 6), ("en:white-wines", 5), ("en:rose-wines", 3), ("en:sparkling-wines", 4),
        ("en:mulled-wines", 2)],
    3: [("en:ciders", 10)],
    4: [("en:scotch-whisky", 3), ("en:whisky", 3), ("en:gins", 3), ("en:vodka", 3), ("en:rums", 3),
        ("en:cognac", 2), ("en:aquavit", 2), ("en:liqueurs", 2)],
    5: [("en:non-alcoholic-beers", 6), ("en:non-alcoholic-wines", 3), ("sv:julmust", 2), ("en:tonic-water", 2),
        ("en:ginger-beer", 2)],
}

# Most specific first: Open Food Facts category -> (English, Swedish) kind of drink.
KINDS = [
    ("en:ginger-beer", "Ginger beer", "Ginger beer"),
    ("en:tonic-water", "Tonic water", "Tonic"),
    ("sv:julmust", "Julmust (Swedish Christmas soda)", "Julmust"),
    ("en:non-alcoholic-beers", "Alcohol-free beer", "Alkoholfri öl"),
    ("en:non-alcoholic-wines", "Alcohol-free wine", "Alkoholfritt vin"),
    ("en:christmas-beers", "Christmas beer", "Julöl"),
    ("en:india-pale-ales", "India pale ale", "India pale ale"),
    ("en:pale-ales", "Pale ale", "Pale ale"),
    ("en:stouts", "Stout", "Stout"),
    ("en:porters", "Porter", "Porter"),
    ("en:wheat-beers", "Wheat beer", "Veteöl"),
    ("en:sour-beers", "Sour beer", "Suröl"),
    ("en:pilsners", "Pilsner", "Pilsner"),
    ("en:lagers", "Lager", "Ljus lager"),
    ("en:ales", "Ale", "Ale"),
    ("en:beers", "Beer", "Öl"),
    ("en:mulled-wines", "Mulled wine (glögg)", "Glögg"),
    ("en:champagnes", "Champagne", "Champagne"),
    ("en:proseccos", "Prosecco", "Prosecco"),
    ("en:cavas", "Cava", "Cava"),
    ("en:sparkling-wines", "Sparkling wine", "Mousserande vin"),
    ("en:rose-wines", "Rosé wine", "Rosévin"),
    ("en:red-wines", "Red wine", "Rött vin"),
    ("en:white-wines", "White wine", "Vitt vin"),
    ("en:fortified-wines", "Fortified wine", "Starkvin"),
    ("en:wines", "Wine", "Vin"),
    ("en:fruit-ciders", "Fruit cider", "Fruktcider"),
    ("en:pear-ciders", "Pear cider", "Päroncider"),
    ("en:ciders", "Cider", "Cider"),
    ("en:scotch-whisky", "Scotch whisky", "Skotsk whisky"),
    ("en:bourbon", "Bourbon", "Bourbon"),
    ("en:whisky", "Whisky", "Whisky"),
    ("en:gins", "Gin", "Gin"),
    ("en:vodka", "Vodka", "Vodka"),
    ("en:rums", "Rum", "Rom"),
    ("en:aquavit", "Aquavit", "Akvavit"),
    ("en:cognac", "Cognac", "Konjak"),
    ("en:liqueurs", "Liqueur", "Likör"),
    ("en:hard-liquors", "Spirit", "Sprit"),
]

COUNTRIES = {  # en:tag -> (English, Swedish) for "made in"
    "en:sweden": ("Sweden", "Sverige"), "en:denmark": ("Denmark", "Danmark"), "en:norway": ("Norway", "Norge"),
    "en:finland": ("Finland", "Finland"), "en:germany": ("Germany", "Tyskland"), "en:france": ("France", "Frankrike"),
    "en:italy": ("Italy", "Italien"), "en:spain": ("Spain", "Spanien"), "en:portugal": ("Portugal", "Portugal"),
    "en:united-kingdom": ("the United Kingdom", "Storbritannien"), "en:scotland": ("Scotland", "Skottland"),
    "en:ireland": ("Ireland", "Irland"), "en:belgium": ("Belgium", "Belgien"), "en:netherlands": ("the Netherlands", "Nederländerna"),
    "en:czech-republic": ("the Czech Republic", "Tjeckien"), "en:poland": ("Poland", "Polen"), "en:austria": ("Austria", "Österrike"),
    "en:united-states": ("the United States", "USA"), "en:mexico": ("Mexico", "Mexiko"), "en:chile": ("Chile", "Chile"),
    "en:argentina": ("Argentina", "Argentina"), "en:south-africa": ("South Africa", "Sydafrika"),
    "en:australia": ("Australia", "Australien"), "en:new-zealand": ("New Zealand", "Nya Zeeland"),
    "en:japan": ("Japan", "Japan"), "en:jamaica": ("Jamaica", "Jamaica"), "en:cuba": ("Cuba", "Kuba"),
    "en:greece": ("Greece", "Grekland"), "en:hungary": ("Hungary", "Ungern"), "en:estonia": ("Estonia", "Estland"),
}

# Hand-checked corrections, by barcode (names typed in other languages, wrong kind of drink, label text in the
# ingredients). "skip" leaves a product out; the next candidate in its search takes its place.
OVERRIDES = {
    "5410908000036": {"name": "Chimay Blue", "kind": ("Belgian dark ale", "Belgisk mörk ale")},
    "5000213101223": {"name": "Guinness Draught"},
    "4012852101312": {"name": "Neumarkter Lammsbräu Organic Lager"},
    "5410228201144": {"name": "Leffe Bière de Noël"},
    "4304493267879": {"name": "Perlenbacher Pilsner"},
    "4260166240061": {"skip": True},  # brand unclear
    "3296180005394": {"name": "La Vieille Ferme Rosé", "brand": "La Vieille Ferme"},
    "3175520036338": {"name": "La Villageoise Dry White"},
    "5601012011500": {"ingredients": False},  # "Raisins" (French for grapes)
    "3185370729960": {"name": "Moët & Chandon Impérial Brut", "ingredients": False},
    "3147699118368": {"name": "Porto Cruz White Port", "kind": ("White port", "Vit portvin")},
    "3438931010411": {"name": "Charles Volner Blanc de Blancs Brut"},
    "3560071246778": {"name": "Carrefour Bio Organic Brut Cider", "brand": "Carrefour Bio"},
    "7314720669557": {"name": "Kiviks Musteri Skånsk Torr Äppelcider", "brand": "Kiviks Musteri"},
    "7314720183138": {"name": "Klassiker Peach Cider"},
    "7393714507020": {"name": "Kopparberg Strawberry & Lime", "brand": "Kopparberg"},
    "2000000037124": {"skip": True},  # shop-internal barcode
    "5010677714006": {"name": "Bombay Sapphire London Dry Gin", "brand": "Bombay Sapphire"},
    "4809015157480": {"name": "Don Papa Baroko Rum", "brand": "Don Papa"},
    "5000281031033": {"name": "Captain Morgan Spiced Gold"},
    "3660989144767": {"skip": True},  # no brand
    "5010327105215": {"ingredients": False},  # French label text
    "8008440214065": {"name": "Birra Peroni Non-Alcoholic", "brand": "Birra Peroni"},
    "5449000280206": {"name": "Schweppes Tonic Water"},
    "7310070002402": {"name": "Carlsberg Pilsner"},
    "7393714574770": {"name": "Sofiero Original"},
    "7310401054070": {"name": "Spendrups Lucky Bait"},
    "4061464823075": {"name": "Hauser White Glühwein", "brand": "Hauser"},
    "84155993": {"name": "Torres Coronas Tempranillo"},
    "8001120907974": {"name": "Coop Vino Bianco"},
    "3800069004448": {"name": "Somersby Mango & Lime Cider"},
    "3182280091828": {"name": "Écusson Organic Cider"},
    "3047100055421": {"name": "Suze", "brand": "Pernod"},
    "3024482270109": {"name": "Rémy Martin VSOP Fine Champagne Cognac"},
    "7310401034799": {"name": "Brutal Brewing A Ship Full of IPA"},
}

# The fields we ask the product API for (asking only for what we need keeps the answers small).
PRODUCT_FIELDS = ",".join([
    "code", "product_name", "product_name_en", "product_name_sv", "brands", "quantity", "product_quantity",
    "product_quantity_unit", "categories_tags", "countries_tags", "origins_tags", "manufacturing_places_tags",
    "nutriments", "alcohol_value", "ingredients_text_en", "ingredients_text_sv", "lang", "image_front_url",
    "images", "selected_images", "packaging_shapes_tags", "obsolete",
])


# --- fetching ---------------------------------------------------------------------------------------------------

def http_json(url, pause):
    """Downloads a URL and reads it as JSON. Waits `pause` seconds afterwards, to be polite to the server.
    Tries up to 6 times, waiting longer each time, before giving up."""
    for attempt in range(6):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": "application/json"})
            with urllib.request.urlopen(req, timeout=60) as r:
                data = json.loads(r.read().decode("utf-8"))
            time.sleep(pause)
            return data
        except Exception as e:  # 503 "temporarily unavailable" and rate limits: wait and try again
            wait = 10 * (attempt + 1)
            print(f"    {e}; retrying in {wait} s", file=sys.stderr)
            time.sleep(wait)
    raise RuntimeError(f"gave up on {url}")


def cached(name, fetch, refresh):
    """Returns the saved copy from the cache folder if there is one; otherwise calls fetch() and saves its result.
    This way the script can be run again without downloading everything again (unless --refresh is given)."""
    path = CACHE / name
    if path.exists() and not refresh:
        return json.loads(path.read_text(encoding="utf-8"))
    data = fetch()
    path.write_text(json.dumps(data, ensure_ascii=False), encoding="utf-8")
    return data


def search(tag, refresh):
    """Barcodes for a category: sold in Sweden first, then the most scanned anywhere."""
    codes = []
    # Two searches: (cache file name, search query) for Sweden only, then for the whole world.
    for name, q in ((f"search-{tag.replace(':', '_')}.json", f'categories:"{tag}" AND countries:"en:sweden"'),
                    (f"search-world-{tag.replace(':', '_')}.json", f'categories:"{tag}"')):
        url = "https://search.openfoodfacts.org/search?" + urllib.parse.urlencode(
            {"q": q, "page_size": 100, "fields": "code", "sort_by": "-unique_scans_n"})
        # "lambda: ..." is a tiny function, so the download only happens if the cache doesn't have it.
        data = cached(name, lambda: http_json(url, 2), refresh)
        # A "list comprehension": the barcode of every hit that isn't in the list yet.
        codes += [h["code"] for h in data.get("hits", []) if h["code"] not in codes]
    return codes


def product(code, refresh):
    """One product's details by barcode, or None if Open Food Facts doesn't have it."""
    url = f"https://world.openfoodfacts.org/api/v2/product/{code}.json?fields={PRODUCT_FIELDS}"
    data = cached(f"product-{code}.json", lambda: http_json(url, 1.5), refresh)
    return data.get("product") if data.get("status") == 1 else None


# --- cleaning -----------------------------------------------------------------------------------------------------

def volume_ml(p):
    """The volume in ml, from the quantity fields (e.g. 33 cl -> 330), or None if missing or unlikely."""
    # First try the tidy number + unit fields...
    qty, unit = p.get("product_quantity"), (p.get("product_quantity_unit") or "").lower()
    try:
        qty = float(qty)
    except (TypeError, ValueError):
        qty = None
    if qty and unit in ("ml", "cl", "l", ""):
        ml = qty * {"ml": 1, "cl": 10, "l": 1000, "": 1}[unit]
    else:
        # ...otherwise look for something like "33 cl" or "0,75 l" in the free-text quantity.
        m = re.search(r"(\d+(?:[.,]\d+)?)\s*(ml|cl|l)\b", (p.get("quantity") or "").lower())
        if not m:
            return None
        ml = float(m.group(1).replace(",", ".")) * {"ml": 1, "cl": 10, "l": 1000}[m.group(2)]
    ml = round(ml)
    # Only normal drink sizes; anything else is probably a typing mistake in the data.
    return ml if 150 <= ml <= 1500 else None


def abv(p):
    """The alcohol percentage ("alcohol by volume"), from the first field that has a believable value, or None."""
    for value in (p.get("alcohol_value"), (p.get("nutriments") or {}).get("alcohol_100g"),
                  (p.get("nutriments") or {}).get("alcohol")):
        try:
            v = float(value)
            if 0 <= v <= 80:
                return round(v, 1)
        except (TypeError, ValueError):
            pass
    return None


def clean_brand(p):
    """The first brand in the comma-separated brands list, or None."""
    brands = [b.strip() for b in (p.get("brands") or "").split(",") if b.strip()]
    return calm_capitals(brands[0]) if brands else None


def tidy(text):
    """Turns HTML codes like &amp; into characters, squeezes spaces, removes "_" marks and capitalises the first letter."""
    text = re.sub(r"\s+", " ", html.unescape(text or "").replace("_", "")).strip()
    return text[:1].upper() + text[1:] if text else ""


def calm_capitals(text):
    """'SIGTUNA Winter IPA' -> 'Sigtuna Winter IPA': long all-capital words become capitalised."""
    # fix() is called for every word the regular expression finds (words may contain "-").
    def fix(m):
        word = m.group(0)
        return "-".join(part.capitalize() for part in word.split("-")) if len(word) > 4 and word.isupper() else word
    return re.sub(r"[^\W\d_]+(?:-[^\W\d_]+)*", fix, text)


def tidy_ingredients(text):
    """Ingredient lists are typed in from labels: drop nutrition facts and footnotes, and calm down CAPITALS."""
    text = tidy(text)
    # Cut at the nutrition facts or a footnote star.
    text = re.split(r"\b(?:energi|energy|näringsvärde|nutrition)|\*", text, flags=re.I)[0].strip(" ,.;:-")
    if not text or re.search(r"kcal|kj\b", text, re.I):
        return ""
    # Mostly CAPITAL letters? Then write the whole list in lower case.
    letters = [c for c in text if c.isalpha()]
    if letters and sum(c.isupper() for c in letters) / len(letters) > 0.5:
        text = text.lower()
    return text[:1].upper() + text[1:]


def display_name(p, brand):
    """The name to show in the shop, with the brand in front if the name doesn't already include it."""
    name = tidy(p.get("product_name") or p.get("product_name_sv") or p.get("product_name_en"))
    # "Carlsberg pilsner, 3,5%" -> "Carlsberg pilsner"; "Apothic Red -Wine" -> "Apothic Red"
    name = re.sub(r"[,\s]+\d+(?:[.,]\d+)?\s*%.*$", "", name)
    name = re.sub(r"\s+-\s*wine$", "", name, flags=re.I).strip(" ,-")
    if not name:
        return None
    if brand and brand.lower() not in name.lower():
        name = f"{brand} {name}"
    return calm_capitals(name)[:200]


def kind(p):
    """The kind of drink as (English, Swedish), e.g. ("Red wine", "Rött vin"), or None if unknown.
    A few kinds are recognised from the name first, then the KINDS list is checked in order."""
    tags = set(p.get("categories_tags") or [])
    name = (p.get("product_name") or "").lower()
    if "en:beers" in tags and re.search(r"\bn?e?ipa\b|india pale", name):
        return "India pale ale", "India pale ale"
    if "en:wines" in tags and "glögg" in name:
        return "Mulled wine (glögg)", "Glögg"
    if "en:wines" in tags and "rosé" in name:
        return "Rosé wine", "Rosévin"
    for tag, en, sv in KINDS:
        if tag in tags:
            return en, sv
    return None


def origin(p):
    """The country it is made in as (English, Swedish), if we know it, else None."""
    for tag in (p.get("origins_tags") or []) + (p.get("manufacturing_places_tags") or []):
        tag = tag if tag.startswith("en:") else "en:" + tag.split(":")[-1]
        if tag in COUNTRIES:
            return COUNTRIES[tag]
    return None


def container(p, ml):
    """Can, box or bottle, as (English, Swedish), for the product description."""
    shapes = " ".join(p.get("packaging_shapes_tags") or [])
    if "can" in shapes:
        return "can", "burk"
    if ml >= 1000 and "box" in shapes:
        return "box", "box"
    return "bottle", "flaska"


def image_info(p):
    """URL of the front photo at 400 px, and who took it."""
    front = None
    selected = (p.get("selected_images") or {}).get("front") or {}
    display = selected.get("display") or {}
    lang = p.get("lang") or "en"
    # Prefer the photo for the product's own language, then Swedish, then English, then any.
    url = display.get(lang) or display.get("sv") or display.get("en") or next(iter(display.values()), None)
    if url:
        # Ask for the 400-pixel version of the photo: "front_sv.12.jpg" -> "front_sv.12.400.jpg".
        front = re.sub(r"\.(\d+)\.jpg$", r".\1.400.jpg", url) if ".400." not in url else url
    front = front or p.get("image_front_url")
    if not front:
        return None, None
    # Find who uploaded the photo: the "front_xx" image points to an image id, which has the uploader's name.
    key = re.search(r"/(front_[a-z]{2})\.", front)
    uploader = None
    images = p.get("images") or {}
    if key and key.group(1) in images:
        imgid = str(images[key.group(1)].get("imgid", ""))
        uploader = (images.get(imgid) or {}).get("uploader")
    return front, uploader


# Kinds that cost more than the category's usual price.
PRICE_FACTOR = {"Champagne": 2.8, "Cognac": 1.6, "Scotch whisky": 1.25, "Sparkling wine": 1.15}


def demo_price(category, ml, alcohol, code, kind_en):
    """A believable price in SEK, not a real one: deposit/packaging + litres x (base + tax per % alcohol)."""
    litres = ml / 1000
    # Per category: (fixed cost per item, price per litre, extra per litre for each % of alcohol).
    fixed, base, per_percent ={1: (6, 38, 2.6), 2: (25, 105, 0), 3: (6, 40, 2.4), 4: (40, 70, 10.5), 5: (5, 32, 0)}[category]
    if category == 5 and "wine" in kind_en.lower():
        base = 95  # alcohol-free wine
    price = (fixed + litres * (base + per_percent * alcohol)) * PRICE_FACTOR.get(kind_en, 1)
    # A little variation so similar drinks don't all cost the same. It comes from a hash of the
    # barcode (not random), so the price is the same every time the script runs.
    jitter = int(hashlib.sha1(code.encode()).hexdigest()[:4], 16) / 0xFFFF  # 0..1, same every run
    price *= 0.85 + 0.45 * jitter
    if price >= 60:
        return int(round(price / 10) * 10 - 1)  # 119, 349 ...
    return int(round(price))


def demo_stock(code):
    """A made-up stock number from the barcode: usually 12-151, but about 1 in 17 drinks is low or sold out."""
    n = int(hashlib.sha1(("stock" + code).encode()).hexdigest()[:4], 16)
    return [0, 4, 8][n % 3] if n % 17 == 0 else 12 + n % 140


def describe(p, category, k, ml, alcohol, brand, ingredients=True):
    """Writes the product description in English and Swedish from the facts, e.g.
    "Lager from X, made in Sweden. 5% alcohol, 330 ml can. Ingredients: ..." """
    kind_en, kind_sv = k
    made = origin(p)
    pack_en, pack_sv = container(p, ml)
    en = kind_en + (f" from {brand}" if brand else "") + (f", made in {made[0]}" if made else "") + "."
    sv = kind_sv + (f" från {brand}" if brand else "") + (f", tillverkad i {made[1]}" if made else "") + "."
    if alcohol > 0.5 and category != 5:
        en += f" {alcohol:g}% alcohol, {ml} ml {pack_en}."
        sv += f" {str(alcohol).replace('.', ',').removesuffix(',0')} % alkohol, {pack_sv} på {ml} ml."
    else:
        en += f" Alcohol-free, {ml} ml {pack_en}."
        sv += f" Alkoholfri, {pack_sv} på {ml} ml."
    ing_en, ing_sv = tidy_ingredients(p.get("ingredients_text_en")), tidy_ingredients(p.get("ingredients_text_sv"))
    if not ingredients:
        ing_en = ing_sv = ""
    if ing_en and len(ing_en) <= 400:
        en += f" Ingredients: {ing_en.rstrip('.')}."
    if ing_sv and len(ing_sv) <= 400:
        sv += f" Ingredienser: {ing_sv.rstrip('.')}."
    return en, sv


def fit_photo(raw, dest):
    """Shrinks the photo to fit inside 280x380 and centres it on a 300x400 cream card, saved as a small JPEG."""
    img = Image.open(io.BytesIO(raw)).convert("RGB")
    img.thumbnail((280, 380), Image.LANCZOS)
    card = Image.new("RGB", (300, 400), CREAM)
    card.paste(img, ((300 - img.width) // 2, (400 - img.height) // 2))
    card.save(dest, "JPEG", quality=82, optimize=True, progressive=True)


def download(url, refresh):
    """Downloads a photo (or uses the cached copy) and returns its bytes."""
    path = CACHE / ("img-" + hashlib.sha1(url.encode()).hexdigest() + ".jpg")
    if not path.exists() or refresh:
        req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
        with urllib.request.urlopen(req, timeout=60) as r:
            path.write_bytes(r.read())
        time.sleep(0.3)
    return path.read_bytes()


# --- main ---------------------------------------------------------------------------------------------------------

def main():
    """Runs the whole import: search, pick, download photos, write the JSON file."""
    # Print Swedish letters (å, ä, ö) correctly in the Windows console.
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    # Read the command-line options (only --refresh).
    ap = argparse.ArgumentParser()
    ap.add_argument("--refresh", action="store_true")
    args = ap.parse_args()
    CACHE.mkdir(parents=True, exist_ok=True)
    OUT_IMAGES.mkdir(parents=True, exist_ok=True)

    # chosen = the products we keep; the two sets stop the same barcode or name being picked twice.
    chosen, seen_codes, seen_names = [], set(), set()
    for category, searches in PLAN.items():
        for tag, want in searches:
            codes = search(tag, args.refresh)
            print(f"category {category} {tag}: {len(codes)} found, keeping {want}")
            kept = 0
            for code in codes:
                if kept >= want:
                    break
                if code in seen_codes:
                    continue
                p = product(code, args.refresh)
                if not p or p.get("obsolete"):
                    continue
                # Hand-made corrections for particular products (see OVERRIDES above).
                fix = OVERRIDES.get(code, {})
                if fix.get("skip"):
                    continue
                brand = fix.get("brand") or clean_brand(p)
                name, ml, alcohol, k = fix.get("name") or display_name(p, brand), volume_ml(p), abv(p), fix.get("kind") or kind(p)
                tags = set(p.get("categories_tags") or [])
                # Skip products missing a name, volume or kind, and names we already have.
                if not name or not ml or not k or name.lower() in seen_names:
                    continue
                # Make sure the alcohol fits the shop category: alcohol-free drinks in category 5,
                # real alcohol elsewhere, and at least 15% for spirits ("&" = what two sets have in common).
                non_alcoholic = bool(tags & {"en:non-alcoholic-beers", "en:non-alcoholic-wines",
                                             "en:non-alcoholic-beverages"}) and not (alcohol and alcohol > 0.5)
                if category == 5:
                    if alcohol and alcohol > 0.5:  # e.g. alcoholic ginger beer
                        continue
                    if not non_alcoholic and tag not in ("sv:julmust", "en:tonic-water", "en:ginger-beer"):
                        continue
                    alcohol = alcohol or 0.0
                else:
                    if non_alcoholic or alcohol is None or alcohol <= 0.5:
                        continue
                    if category == 4 and alcohol < 15:
                        continue
                image_url, uploader = image_info(p)
                if not image_url:
                    continue
                try:
                    fit_photo(download(image_url, args.refresh), OUT_IMAGES / f"{code}.jpg")
                except Exception as e:
                    print(f"    image for {code} failed: {e}", file=sys.stderr)
                    continue
                # Everything checks out: add the product. The field names match the C# Product class.
                description, description_sv = describe(p, category, k, ml, alcohol, brand, fix.get("ingredients", True))
                chosen.append({
                    "categoryId": category,
                    "barcode": code,
                    "name": name,
                    "brand": brand,
                    "description": description,
                    "descriptionSv": description_sv,
                    "price": demo_price(category, ml, alcohol, code, k[0]),
                    "imageUrl": f"/images/products/off/{code}.jpg",
                    "alcoholPercent": alcohol,
                    "volumeMl": ml,
                    "stock": demo_stock(code),
                    "sourceUrl": f"https://world.openfoodfacts.org/product/{code}",
                    "imageCredit": uploader,
                })
                seen_codes.add(code)
                seen_names.add(name.lower())
                kept += 1
                print(f"    + {name} ({ml} ml, {alcohol}%)")

    # Sort by category, then name, and number them 6001, 6002, ...
    chosen.sort(key=lambda x: (x["categoryId"], x["name"].lower()))
    for i, item in enumerate(chosen):
        item["id"] = FIRST_ID + i
    # Remove photos of products that are no longer chosen.
    keep = {f"{x['barcode']}.jpg" for x in chosen}
    for f in OUT_IMAGES.glob("*.jpg"):
        if f.name not in keep:
            f.unlink()
    OUT_JSON.parent.mkdir(parents=True, exist_ok=True)
    OUT_JSON.write_text(json.dumps(chosen, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    counts = {c: sum(1 for x in chosen if x["categoryId"] == c) for c in PLAN}
    print(f"\n{len(chosen)} products written to {OUT_JSON.relative_to(ROOT)} (per category: {counts})")


# Only run main() when the file is started as a script (not when another file imports it).
if __name__ == "__main__":
    main()
