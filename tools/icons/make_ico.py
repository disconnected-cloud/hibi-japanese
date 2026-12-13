# app.ico из PNG, отрисованных app-icon.js: каждый размер — свой кадр (мелкие — с лицом крупнее)
import sys, os
from PIL import Image
src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "out")
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
frames = [Image.open(os.path.join(src, f"app-{s}.png")).convert("RGBA") for s in sizes]
dst = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "app.ico")
frames[-1].save(dst, format="ICO", sizes=[(s, s) for s in sizes], append_images=frames[:-1])
print("ok", dst)
