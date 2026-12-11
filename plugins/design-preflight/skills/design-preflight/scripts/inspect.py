#!/usr/bin/env python3
"""Measure design files before delivery.

For every image: exact size, aspect ratio, the format it matches, DPI, colour mode,
file size. Writes three kinds of preview images for Claude to look at:

  <name>__phone.png      the image at phone-feed width (390 px), for the legibility test
  <name>__safezone.png   9:16 files with the Reels/Stories no-go zones shaded red
  contact_sheet.png      every file side by side, to check the set looks like one family

For PDFs (print files): page size in mm, number of pages, and the effective DPI of
every embedded image at its printed size.

Usage:
  python inspect.py <file-or-folder> [...] [--out DIR] [--print A5|A4|A3|<w>x<h>mm]

Subfolders named "Old" (any case) are skipped: that is where old versions belong.
Previews go to a new temporary folder unless --out is given; the path is printed.

--print gives the physical size of image files that will be printed, so the effective
DPI can be checked (300 is the normal target; very large banners can be lower).

Needs Pillow (pip install pillow). pypdf is optional (pip install pypdf) for PDFs.
Exit code 0 = ran, 2 = missing dependency or no files.
"""
import argparse
import json
import os
import sys
import tempfile

try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:
    print("Pillow is missing. Install it with:  pip install pillow")
    sys.exit(2)

Image.MAX_IMAGE_PIXELS = None

OLD_DIRS = {"old"}

IMAGE_EXT = {".jpg", ".jpeg", ".png", ".webp", ".tif", ".tiff", ".gif", ".bmp"}

# Known delivery formats (width x height) and what they are for.
KNOWN = {
    (1080, 1080): "Feed square 1:1",
    (1200, 1200): "Feed square 1:1",
    (1080, 1350): "Feed portrait 4:5",
    (1080, 1920): "Stories/Reels 9:16",
    (1200, 628): "Link ad / wide 1.91:1",
    (628, 1200): "Wide 1.91:1 (rotated?) check",
    (1920, 1080): "Landscape 16:9 (TV/video)",
    (1200, 900): "Google Business Profile 4:3",
    (300, 250): "Google Display medium rectangle",
    (728, 90): "Google Display leaderboard",
    (160, 600): "Google Display skyscraper",
    (300, 600): "Google Display half page",
    (320, 50): "Google Display mobile banner",
    (820, 312): "Facebook cover",
    (1584, 396): "LinkedIn cover",
}

PAPER_MM = {"A6": (105, 148), "A5": (148, 210), "A4": (210, 297), "A3": (297, 420),
            "A2": (420, 594), "A1": (594, 841), "A0": (841, 1189)}

META_MAX_BYTES = 30 * 1024 * 1024


def parse_print(spec):
    if not spec:
        return None
    s = spec.strip().upper()
    if s in PAPER_MM:
        return PAPER_MM[s]
    s = s.replace("MM", "")
    if "X" in s:
        w, h = s.split("X", 1)
        return (float(w), float(h))
    raise SystemExit(f"--print: cannot read '{spec}'. Use A5, A4 or e.g. 600x800mm")


def ratio_name(w, h):
    r = w / h
    for name, val in (("1:1", 1.0), ("4:5", 0.8), ("9:16", 0.5625), ("16:9", 1.7778),
                      ("1.91:1", 1.91), ("4:3", 1.3333), ("3:4", 0.75), ("2:3", 0.6667),
                      ("3:2", 1.5)):
        if abs(r - val) < 0.01:
            return name
    return f"{r:.3f}:1"


def font(size):
    for f in ("arial.ttf", "Arial.ttf", "DejaVuSans.ttf", "Helvetica.ttc"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            continue
    return ImageFont.load_default()


def phone_preview(im, path):
    w = 390
    h = round(im.height * w / im.width)
    im.convert("RGB").resize((w, h), Image.LANCZOS).save(path)


def safezone_overlay(im, path):
    base = im.convert("RGBA")
    W, H = base.size
    over = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    red = (255, 0, 0, 90)
    d.rectangle([0, 0, W, int(H * 0.14)], fill=red)            # top 14 %: profile, name
    d.rectangle([0, int(H * 0.65), W, H], fill=red)            # bottom 35 %: caption, CTA (Reels)
    side = int(W * 0.06)
    d.rectangle([0, 0, side, H], fill=(255, 140, 0, 70))       # side margins 6 %
    d.rectangle([W - side, 0, W, H], fill=(255, 140, 0, 70))
    d.text((12, 8), "NO TEXT / LOGO / PRODUCT IN RED", fill=(255, 255, 255, 255), font=font(max(14, W // 40)))
    Image.alpha_composite(base, over).convert("RGB").save(path)


def contact_sheet(items, path):
    thumbs = []
    for it in items:
        try:
            im = Image.open(it["path"]).convert("RGB")
        except Exception:
            continue
        im.thumbnail((360, 360))
        thumbs.append((im, f'{it["file"]}  {it["width"]}x{it["height"]}'))
    if not thumbs:
        return False
    cols = min(4, len(thumbs))
    rows = (len(thumbs) + cols - 1) // cols
    cell_w, cell_h = 380, 410
    sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (235, 235, 235))
    d = ImageDraw.Draw(sheet)
    f = font(13)
    for i, (im, label) in enumerate(thumbs):
        x, y = (i % cols) * cell_w + 10, (i // cols) * cell_h + 10
        sheet.paste(im, (x, y))
        d.text((x, y + 365), label[:52], fill=(0, 0, 0), font=f)
    sheet.save(path)
    return True


def inspect_image(path, label, stem, out_dir, print_mm):
    info = {"file": label, "path": path, "kind": "image",
            "bytes": os.path.getsize(path), "flags": []}
    try:
        im = Image.open(path)
        im.load()
    except Exception as e:
        info["flags"].append(f"cannot open: {e}")
        return info
    w, h = im.size
    info.update(width=w, height=h, ratio=ratio_name(w, h), mode=im.mode,
                format=im.format, dpi=im.info.get("dpi"))
    info["matches"] = KNOWN.get((w, h), "NOT A STANDARD SIZE - check the task")
    if info["bytes"] > META_MAX_BYTES:
        info["flags"].append("over 30 MB: Meta will refuse it")
    if im.mode == "CMYK":
        info["flags"].append("CMYK: fine for print, wrong for screen/ads (colours shift). Export RGB for digital")
    transparent = "transparency" in im.info
    if not transparent and "A" in im.getbands():
        transparent = im.getchannel("A").getextrema()[0] < 255
    if transparent:
        info["flags"].append("has transparent areas: check it looks right on white AND dark backgrounds")
    if print_mm:
        wi, hi = print_mm[0] / 25.4, print_mm[1] / 25.4
        if (w > h) != (print_mm[0] > print_mm[1]) and abs(w - h) > 10:
            wi, hi = hi, wi
        eff = min(w / wi, h / hi)
        info["effective_print_dpi"] = round(eff)
        if eff < 300:
            info["flags"].append(f"only {round(eff)} dpi at {print_mm[0]:g}x{print_mm[1]:g} mm - "
                                 "300 is the normal target (large banners: ask the printer)")
    pp = os.path.join(out_dir, f"{stem}__phone.png")
    phone_preview(im, pp)
    info["phone_preview"] = pp
    if info["ratio"] == "9:16":
        sz = os.path.join(out_dir, f"{stem}__safezone.png")
        safezone_overlay(im, sz)
        info["safezone_overlay"] = sz
    return info


def font_embedded(f):
    """True when the font's glyphs are in the PDF. Type0 fonts keep the descriptor on the
    descendant font; Type3 fonts are drawn by the PDF itself."""
    sub = f.get("/Subtype")
    if sub == "/Type3":
        return True
    if sub == "/Type0":
        desc_fonts = f.get("/DescendantFonts")
        if desc_fonts:
            desc_fonts = desc_fonts.get_object()
            if len(desc_fonts):
                f = desc_fonts[0].get_object()
    desc = f.get("/FontDescriptor")
    if not desc:
        return False
    desc = desc.get_object()
    return any(k in desc for k in ("/FontFile", "/FontFile2", "/FontFile3"))


def collect_fonts(res, fonts, seen):
    """Fonts in a resource dictionary and in every form XObject inside it."""
    if not res:
        return
    res = res.get_object()
    if id(res) in seen:
        return
    seen.add(id(res))
    for f in (res.get("/Font") or {}).values():
        f = f.get_object()
        fonts.add((str(f.get("/BaseFont")), font_embedded(f)))
    for x in (res.get("/XObject") or {}).values():
        x = x.get_object()
        if x.get("/Subtype") == "/Form":
            collect_fonts(x.get("/Resources"), fonts, seen)


def inspect_pdf(path, label):
    info = {"file": label, "path": path, "kind": "pdf",
            "bytes": os.path.getsize(path), "flags": []}
    try:
        from pypdf import PdfReader
    except ImportError:
        info["flags"].append("pypdf missing (pip install pypdf): page size and image DPI not checked")
        return info
    try:
        r = PdfReader(path)
    except Exception as e:
        info["flags"].append(f"cannot open: {e}")
        return info
    pages = []
    for n, p in enumerate(r.pages, 1):
        mb, tb = p.mediabox, p.trimbox
        pw_mm = float(mb.width) * 25.4 / 72
        ph_mm = float(mb.height) * 25.4 / 72
        trim = (float(tb.width) * 25.4 / 72, float(tb.height) * 25.4 / 72)
        pg = {"page": n, "media_mm": [round(pw_mm, 1), round(ph_mm, 1)],
              "trim_mm": [round(trim[0], 1), round(trim[1], 1)]}
        if abs(pw_mm - trim[0]) < 0.5:
            pg["bleed"] = "none found (media = trim). Printers usually want 3 mm bleed"
        else:
            pg["bleed_mm"] = round((pw_mm - trim[0]) / 2, 1)
        low = []
        try:
            for img in p.images:
                iw, ih = img.image.size
                # Conservative: assume the image fills the page; real placement may be smaller (higher dpi).
                eff = min(iw / (pw_mm / 25.4), ih / (ph_mm / 25.4))
                if eff < 300:
                    low.append(f"{img.name} {iw}x{ih}px ~{round(eff)} dpi if it fills the page")
        except Exception as e:
            low.append(f"could not read images: {e}")
        if low:
            pg["check_images"] = low
        pages.append(pg)
    info["pages"] = pages
    fonts, seen = set(), set()
    try:
        for p in r.pages:
            collect_fonts(p.get("/Resources"), fonts, seen)
    except Exception as e:
        info["flags"].append(f"could not read all fonts: {e}")
    not_emb = [n for n, e in fonts if not e]
    if not_emb:
        info["flags"].append("fonts NOT embedded: " + ", ".join(sorted(not_emb)) + " (embed or outline them)")
    return info


def collect(paths):
    """(path, label) for every file; label is the path relative to the folder given.
    Also returns the "Old" folders that were skipped."""
    files, old = [], []
    for p in paths:
        if os.path.isdir(p):
            for root, dirs, names in os.walk(p):
                for d in sorted(dirs):
                    if d.lower() in OLD_DIRS:
                        old.append(os.path.relpath(os.path.join(root, d), p))
                dirs[:] = sorted(d for d in dirs if d.lower() not in OLD_DIRS)
                for n in sorted(names):
                    full = os.path.join(root, n)
                    files.append((full, os.path.relpath(full, p).replace(os.sep, "/")))
        else:
            files.append((p, os.path.basename(p)))
    return files, old


def preview_stem(label, used):
    """A file-name-safe stem that is unique across subfolders."""
    stem = os.path.splitext(label)[0].replace("/", "__")
    base, n = stem, 2
    while stem.lower() in used:
        stem, n = f"{base}_{n}", n + 1
    used.add(stem.lower())
    return stem


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("paths", nargs="+")
    ap.add_argument("--out", default=None, help="folder for previews (default: a new temporary folder)")
    ap.add_argument("--print", dest="print_size", default=None, help="physical print size, e.g. A5 or 600x800mm")
    a = ap.parse_args()

    out_dir = a.out or tempfile.mkdtemp(prefix="preflight-")
    os.makedirs(out_dir, exist_ok=True)
    print_mm = parse_print(a.print_size)

    results, skipped, used = [], [], set()
    files, old_dirs = collect(a.paths)
    out_abs = os.path.abspath(out_dir) + os.sep
    for f, label in files:
        if os.path.abspath(f).startswith(out_abs):
            continue
        ext = os.path.splitext(f)[1].lower()
        if ext in IMAGE_EXT:
            results.append(inspect_image(f, label, preview_stem(label, used), out_dir, print_mm))
        elif ext == ".pdf":
            results.append(inspect_pdf(f, label))
        else:
            skipped.append(label)

    if not results:
        print("No image or PDF files found.")
        sys.exit(2)

    imgs = [r for r in results if r["kind"] == "image" and "width" in r]
    sheet = os.path.join(out_dir, "contact_sheet.png")
    has_sheet = contact_sheet(imgs, sheet) if len(imgs) > 1 else False

    print(f"{len(results)} file(s) checked. Previews in: {out_dir}\n")
    for r in results:
        if r["kind"] == "image" and "width" in r:
            line = f'- {r["file"]}: {r["width"]}x{r["height"]} ({r["ratio"]}) = {r["matches"]}; {r["mode"]}; {r["bytes"] // 1024} KB'
            if r.get("dpi"):
                line += f'; dpi tag {tuple(round(x) for x in r["dpi"])}'
            if "effective_print_dpi" in r:
                line += f'; {r["effective_print_dpi"]} dpi at print size'
        else:
            line = f'- {r["file"]} ({r["kind"]})'
            for pg in r.get("pages", []):
                line += f'\n    page {pg["page"]}: {pg["media_mm"][0]}x{pg["media_mm"][1]} mm'
                line += f', bleed {pg["bleed_mm"]} mm' if "bleed_mm" in pg else f', {pg.get("bleed", "")}'
                for c in pg.get("check_images", []):
                    line += f"\n      low-res? {c}"
        print(line)
        for fl in r["flags"]:
            print(f"    ! {fl}")
    if skipped:
        print(f"\nNot checked (not an image or PDF): {', '.join(skipped)}")
    if old_dirs:
        print(f"\nSkipped old-version folders: {', '.join(old_dirs)}")
    if has_sheet:
        print(f"\nContact sheet: {sheet}")
    with open(os.path.join(out_dir, "report.json"), "w", encoding="utf-8") as fh:
        json.dump(results, fh, ensure_ascii=False, indent=1, default=str)


if __name__ == "__main__":
    main()
