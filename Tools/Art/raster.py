import json, os, subprocess
from PIL import Image
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Packages/com.kruchaang.mytharmy/Content/Art"))
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get("TMPDIR", "/tmp")
S = 4
order = json.load(open(os.path.join(HERE, "order.json")))
W = 2048
x = y = 0; rowh = 0; pos = []
for f, n, w, h in order:
    pw, ph = w * S, h * S
    if x + pw > W:
        x = 0; y += rowh; rowh = 0
    pos.append((x, y, pw, ph)); x += pw; rowh = max(rowh, ph)
H = y + rowh
imgs = "".join(f'<img src="file://{ROOT}/{f}/{n}.svg" style="position:absolute;left:{px}px;top:{py}px;width:{pw}px;height:{ph}px">'.replace("//" + ROOT + "//", "//" + ROOT + "/") for (f, n, w, h), (px, py, pw, ph) in zip(order, pos))
open(os.path.join(OUT, "sheet.html"), "w").write(f'<html><body style="margin:0;background:transparent">{imgs}</body></html>')
out = os.path.join(OUT, "sheet.png")
subprocess.run(["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "--headless=new", "--disable-gpu", "--hide-scrollbars",
    "--default-background-color=00000000", f"--window-size={W},{H}", f"--screenshot={out}", f"file://{OUT}/sheet.html"], check=True, capture_output=True)
sheet = Image.open(out).convert("RGBA")
print(sheet.size, (W, H))
for (f, n, w, h), (px, py, pw, ph) in zip(order, pos):
    im = sheet.crop((px, py, px + pw, py + ph)).resize((w, h), Image.LANCZOS)
    im.save(os.path.join(ROOT, f, n + ".png") if f else os.path.join(ROOT, n + ".png"))
