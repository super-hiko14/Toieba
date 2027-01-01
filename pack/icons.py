#!/usr/bin/env python3
"""
元の絵から、3 つの OS とサイトで使うアイコンを全部作る。  (Pillow を使う)

    python3 pack/icons.py [--site ../portfolio] [--mac-back '#FBFAF7'] [--out 試しの置き場所]

元の絵は、リポジトリ直下の PNG。正方形で、背景は透明のまま。
    icon.png        かならず要る。ドット絵なら 1 マス 1 ピクセルのまま。まわりの空きは勝手に取る (大きく書き出したものでもよい)、なめらかな絵なら 1024x1024
    icon_16_16.png  あれば 16px にそのまま使う (トレイやブラウザのタブ用)。ほかに icon_24_24.png、icon_32_32.png なども置ける
    icon_mono.png   あれば Mac のメニューバーに使う 1 色の絵。なければ、絵の濃いところから作る
"""
import argparse, io, math, pathlib, struct
from PIL import Image, ImageChops, ImageColor, ImageDraw, ImageFilter

root = pathlib.Path(__file__).resolve().parents[1]
NEAR, SOFT = Image.Resampling.NEAREST, Image.Resampling.LANCZOS


def dots(im):
    """ドット絵なら、1 マス 1 ピクセルに戻した絵。なめらかな絵なら None。"""
    if im.width <= 64: return im
    for n in (16, 18, 20, 24, 32, 40, 48, 64):
        small = im.resize((n, n), NEAR)
        back = small.resize(im.size, NEAR)
        # 割り切れない大きさで書き出した絵は、マスの境目が 1 ピクセルずれることがある。そのくらいは同じとみなす
        r, g, b, a = ImageChops.difference(im, back).split()
        off = sum(ImageChops.lighter(ImageChops.lighter(r, g), ImageChops.lighter(b, a)).histogram()[25:])
        if off < im.width * im.height * .02: return small
    return None


class Art:
    def __init__(self, folder):
        self.full = Image.open(folder / "icon.png").convert("RGBA")
        if self.full.width != self.full.height: raise SystemExit(f"icon.png が正方形ではありません: {self.full.size}")
        self.dot = dots(self.full)
        if self.dot and (box := self.dot.getbbox()):   # まわりの空いたマスは取る (そのままだと、小さい場所でよけいに小さくなる)
            w, h = box[2] - box[0], box[3] - box[1]; n = max(w, h); x, y = box[0] - (n - w) // 2, box[1] - (n - h) // 2
            self.dot = self.dot.crop((x, y, x + n, y + n)); self.full = self.dot.resize((n * 32, n * 32), NEAR)
        if self.dot is None and self.full.width < 512: raise SystemExit(f"なめらかな絵は 1024x1024 でください (いまは {self.full.width})")
        self.own = {}
        for p in folder.glob("icon_*_*.png"):
            n = int(p.stem.split("_")[1]); im = Image.open(p).convert("RGBA")
            if im.size != (n, n): raise SystemExit(f"{p.name} の大きさが {im.size} です")
            self.own[n] = im

    def at(self, n, own=True):
        """n ピクセルの絵。その大きさで描いた絵があれば、それ。"""
        if own and n in self.own: return self.own[n].copy()
        if self.dot is None: return self.full.resize((n, n), SOFT)
        k = self.dot.width
        if n % k == 0: return self.dot.resize((n, n), NEAR)
        # 少しだけ大きい (20px など) ときは、広げるとにじむだけなので、くっきりしたまま真ん中に置く
        if k < n < k * 1.5: out = Image.new("RGBA", (n, n)); out.alpha_composite(self.dot, ((n - k) // 2,) * 2); return out
        # 割り切れない大きさ: 小さいほうの絵が半分なら、そこから。ちょうど何倍かに広げてから縮めると、にじみが最小になる
        src = self.own[16] if own and 16 in self.own and n < k else self.dot
        m = math.ceil(n / src.width) * 4 * src.width
        return premultiplied(src.resize((m, m), NEAR), n)


def premultiplied(im, n):
    """透明なところの色がにじまないように縮める。"""
    r, g, b, a = im.split()
    parts = [ImageChops.multiply(c, a).resize((n, n), Image.Resampling.BOX) for c in (r, g, b)]
    a = a.resize((n, n), Image.Resampling.BOX)
    out = Image.merge("RGBA", (*parts, a)); px = out.load()
    for y in range(n):
        for x in range(n):
            r, g, b, t = px[x, y]
            if t: px[x, y] = (min(255, r * 255 // t), min(255, g * 255 // t), min(255, b * 255 // t), t)
    return out


def squircle(size, inset):
    S = size * 2; c = S / 2; a = c - inset * 2; pts = []
    for i in range(1440):
        t = 2 * math.pi * i / 1440; u, v = math.cos(t), math.sin(t)
        pts.append((c + a * math.copysign(abs(u) ** .4, u), c + a * math.copysign(abs(v) ** .4, v)))
    m = Image.new("L", (S, S), 0); ImageDraw.Draw(m).polygon(pts, fill=255)
    return m.resize((size, size), SOFT)


def mac(art, back):
    """Mac は角の丸い四角がきまり。四角いっぱいに塗った絵はその形に切り、そうでない絵は台にのせる。"""
    out = Image.new("RGBA", (1024, 1024)); mask = squircle(1024, 100)
    alpha = art.full.getchannel("A"); filled = sum(alpha.histogram()[201:]) / (alpha.width * alpha.height)
    if filled > .93:
        im = art.at(art.dot.width * round(900 / art.dot.width) if art.dot else 860, own=False)
        layer = Image.new("RGBA", out.size); layer.alpha_composite(im, ((1024 - im.width) // 2,) * 2)
        out.paste(layer, (0, 0), ImageChops.multiply(mask, layer.getchannel("A"))); return out
    # 白い窓の上でも台の形がわかるように、Mac のほかのアイコンと同じうすい影と、ふちの線を付ける
    shade = Image.new("L", out.size, 0); shade.paste(mask, (0, 12)); shade = shade.filter(ImageFilter.GaussianBlur(14)).point([v * 30 // 100 for v in range(256)])
    out.putalpha(shade)
    out.paste(Image.new("RGBA", out.size, tuple(v * 90 // 100 for v in ImageColor.getrgb(back)) + (255,)), (0, 0), mask)
    inner = squircle(1024, 105); out.paste(Image.new("RGBA", out.size, back), (0, 0), inner)
    im = art.at(art.dot.width * max(1, int(672 / art.dot.width)) if art.dot else 620, own=False)
    box = im.getbbox(); im = im.crop(box)
    out.alpha_composite(im, ((1024 - im.width) // 2, (1024 - im.height) // 2)); return out


def mono(folder, art):
    """Mac のメニューバー (18pt の 2 倍)。色は Mac が付けるので、濃さだけの絵にする。"""
    p = folder / "icon_mono.png"
    if p.exists(): im = Image.open(p).convert("RGBA"); im = im.resize((32, 32), NEAR if im.width <= 32 else SOFT); a = im.getchannel("A")
    else:
        im = art.at(32); g = im.convert("L"); al = im.getchannel("A")
        seen = [v for v, t in zip(g.tobytes(), al.tobytes()) if t > 128]; lo, hi = min(seen), max(seen)
        a = ImageChops.multiply(g.point([max(0, min(255, round(255 * (1.35 - 1.7 * (v - lo) / max(1, hi - lo))))) for v in range(256)]), al)
    out = Image.new("RGBA", (36, 36)); black = Image.new("RGBA", (32, 32), (0, 0, 0, 255)); black.putalpha(a)
    out.alpha_composite(black, (2, 2)); return out


def ico(art, path):
    sizes = (16, 20, 24, 32, 40, 48, 64, 128, 256); data = []
    for n in sizes: b = io.BytesIO(); art.at(n).save(b, "PNG", optimize=True); data.append(b.getvalue())
    at = 6 + 16 * len(sizes)
    with open(path, "wb") as f:
        f.write(struct.pack("<HHH", 0, 1, len(sizes)))
        for n, d in zip(sizes, data): f.write(struct.pack("<BBBBHHII", n % 256, n % 256, 0, 0, 1, 32, len(d), at)); at += len(d)
        for d in data: f.write(d)


def main():
    a = argparse.ArgumentParser(); a.add_argument("--site"); a.add_argument("--mac-back", default="#FBFAF7"); a.add_argument("--out"); a.add_argument("--art"); o = a.parse_args()
    folder = pathlib.Path(o.art) if o.art else root; art = Art(folder)
    base = pathlib.Path(o.out) if o.out else root
    site = (base / "site") if o.out else (pathlib.Path(o.site) if o.site else None)
    def put(im, p): p.parent.mkdir(parents=True, exist_ok=True); im.save(p, optimize=True); print(p, im.size)
    (base / "src").mkdir(parents=True, exist_ok=True); ico(art, base / "src/toieba.ico"); print(base / "src/toieba.ico")
    put(art.at(512, own=False), base / "ui/Assets/icon.png")
    put(mono(folder, art), base / "ui/Assets/menubar.png")
    put(mac(art, o.mac_back), base / "pack/mac/icon.png")
    for n in (48, 64, 128, 256): put(art.at(n), base / f"pack/linux/icons/{n}.png")
    put(art.at(128), base / "docs/icon.png")
    if site:
        for n in (192, 512): put(art.at(n), site / f"monooki/toieba/icon-{n}.png")
        apple = Image.new("RGBA", (180, 180), "#F1EFEA"); im = art.at(144); apple.alpha_composite(im, (18, 18)); put(apple.convert("RGB"), site / "monooki/toieba/icon-180.png")
        # Android のホーム画面用。丸などに切られても欠けないように、まわりを空ける
        mask = Image.new("RGBA", (512, 512), o.mac_back); im = art.at(320); mask.alpha_composite(im, (96, 96)); put(mask.convert("RGB"), site / "monooki/toieba/icon-maskable-512.png")
        for d in ("toieba-app", "toieba-windows"): put(art.at(128), site / f"monooki/{d}/icon.png")


if __name__ == "__main__": main()
