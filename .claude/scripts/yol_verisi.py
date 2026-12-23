"""Marmara Forum cevresindeki gercek yollari OpenStreetMap'ten okur (ODbL, (c) OpenStreetMap contributors).
Kullanim: python .claude/scripts/yol_verisi.py [yaricap_m=300] [ad_filtresi]
"bina" filtresi yollar yerine binalarin sinir kutusunu yazar.
Cikti: her yol icin etiketler + AVM merkezine gore metre (dogu, kuzey) noktalari. Veri Library/ altinda saklanir."""
import json, math, os, sys, time, urllib.request

LAT, LON = 40.99678, 28.88591          # AVM (OSM way 1273541163)
MX, MY = 111320 * math.cos(math.radians(LAT)), 111050
CACHE = "Library/osm_yollar.json"
KEYS = ("name", "highway", "building", "lanes", "oneway", "width", "layer", "bridge", "tunnel",
        "maxspeed", "turn:lanes", "sidewalk", "service")

sys.stdout.reconfigure(encoding="utf-8")
radius = float(sys.argv[1]) if len(sys.argv) > 1 else 300
flt = sys.argv[2].lower() if len(sys.argv) > 2 else ""
if not os.path.exists(CACHE) or time.time() - os.path.getmtime(CACHE) > 30 * 86400:
    url = "https://api.openstreetmap.org/api/0.6/map.json?bbox=28.8800,40.9925,28.8920,41.0010"
    req = urllib.request.Request(url, headers={"User-Agent": "osm-road-check/1.0"})
    data = urllib.request.urlopen(req, timeout=90).read()
    json.loads(data)
    os.makedirs("Library", exist_ok=True)
    open(CACHE, "wb").write(data)
els = json.load(open(CACHE, encoding="utf-8"))["elements"]
nodes = {e["id"]: ((e["lon"] - LON) * MX, (e["lat"] - LAT) * MY) for e in els if e["type"] == "node"}
if flt == "bina":
    for e in els:
        if e["type"] != "way" or "building" not in e.get("tags", {}): continue
        p = [nodes[i] for i in e["nodes"] if i in nodes]
        if not p or min(math.hypot(*q) for q in p) > radius: continue
        xs, ys = zip(*p); t = e["tags"]
        print(f"way {e['id']} {t.get('name','')} kat={t.get('building:levels','?')} dogu {min(xs):.0f}..{max(xs):.0f} kuzey {min(ys):.0f}..{max(ys):.0f}"
              f" -> oyun z {min(xs)-84:.0f}..{max(xs)-84:.0f}, x {-max(ys)-30:.0f}..{-min(ys)-30:.0f}")
    sys.exit()
for e in els:
    t = e.get("tags", {})
    if e["type"] != "way" or not (t.get("highway") or "Forum" in t.get("name", "")):
        continue
    if t.get("highway") in ("footway", "steps", "path", "platform", "corridor", "elevator"):
        continue
    pts = [nodes[i] for i in e["nodes"] if i in nodes]
    if not any(math.hypot(*p) < radius for p in pts) or flt not in t.get("name", "").lower():
        continue
    length = sum(math.dist(a, b) for a, b in zip(pts, pts[1:]))
    tags = ", ".join(f"{k}={t[k]}" for k in KEYS if k in t)
    print(f"way {e['id']}: {tags}, uzunluk={length:.0f} m\n   (dogu,kuzey) " + " ".join(f"({x:.0f},{y:.0f})" for x, y in pts))
