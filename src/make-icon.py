"""Gera app.ico (webcam branca sobre azul). Requer Pillow; só é preciso rodar para mudar o ícone."""
from pathlib import Path
from PIL import Image, ImageDraw

S = 1024
img = Image.new("RGBA", (S, S))
d = ImageDraw.Draw(img)
def circle(cx, cy, r, fill): d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=fill)
BLUE, WHITE = (20, 120, 230, 255), (255, 255, 255, 255)
d.rounded_rectangle((16, 16, S - 16, S - 16), 230, fill=BLUE)
circle(512, 440, 300, WHITE)
circle(512, 440, 205, BLUE)
circle(512, 440, 105, WHITE)
d.rounded_rectangle((262, 800, 762, 890), 45, fill=WHITE)
img.save(Path(__file__).with_name("app.ico"), sizes=[(n, n) for n in (16, 20, 24, 32, 40, 48, 64, 256)], bitmap_format="bmp")
