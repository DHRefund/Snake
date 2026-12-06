"""Assets for the premium screen redesign (headers, tabs, pills, skin cards, round HUD buttons)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from btnkit import *

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)


def btn(name, size, theme, shape, rows, **kw):
    b = Button(*size, theme=theme, shape=shape, **kw).body()
    if rows:
        b.content(rows)
    kb = save_png(b.finish(), os.path.join(OUT, name + ".png")) / 1024
    print(f"{name:34s} {size[0]}x{size[1]} {kb:5.1f}KB", flush=True)


def title(name, text, fill):
    img = text_image(text, 96, fill=fill)
    img.save(os.path.join(OUT, name + ".png"), optimize=True)
    print(f"{name:34s} {img.size[0]}x{img.size[1]}", flush=True)


I = lambda fn, size=0.62, w=1.0, **kw: ("icon", fn, size, kw, w)
ROUND = (160, 160)

# round header / HUD buttons
btn("btn_round_back_v2", ROUND, "yellow", "circle", [[I(icon_arrow, 0.5, dir="left")]])
btn("btn_round_pause_v2", ROUND, "yellow", "circle", [[I(icon_pause, 0.46)]])
btn("btn_round_blank_blue_v2", ROUND, "blue", "circle", [])
# pills (fixed-size art; text / icons are separate objects)
btn("coin_pill_v2", (300, 100), "cream", "rrect", [], radius=44, lip=10, stitch=False, ticks=False)
btn("level_pill_v2", (420, 110), "cream", "rrect", [], radius=48, lip=12, stitch=False, ticks=False)
# segmented tabs: selected = yellow, other = blue
btn("tab_on_v2", (320, 124), "yellow", "rrect", [], radius=40, lip=12, ticks=False)
btn("tab_off_v2", (320, 124), "blue", "rrect", [], radius=40, lip=12, ticks=False)
# cosmetics cells
btn("skin_card_v2", (280, 300), "cream", "rrect", [], radius=44, lip=14, stitch=True, ticks=False, gloss=False)
btn("btn_skin_use_v2", (210, 92), "green", "rrect", [], radius=34, lip=10, stitch=False, ticks=False)
btn("btn_skin_price_v2", (210, 92), "yellow", "rrect", [], radius=34, lip=10, stitch=False, ticks=False)

# selected frame: thick green rounded ring with transparent centre
from PIL import ImageDraw as _D
w, h, r, t = 300, 320, 52, 12
img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
d = _D.Draw(img)
d.rounded_rectangle((0, 0, w * SS - 1, h * SS - 1), r * SS, fill=OUTLINE + (255,))
d.rounded_rectangle((3 * SS, 3 * SS, w * SS - 3 * SS, h * SS - 3 * SS), (r - 3) * SS, fill=(110, 214, 60, 255))
d.rounded_rectangle((t * SS, t * SS, w * SS - t * SS, h * SS - t * SS), (r - t) * SS, fill=OUTLINE + (255,))
d.rounded_rectangle(((t + 3) * SS, (t + 3) * SS, w * SS - (t + 3) * SS, h * SS - (t + 3) * SS), (r - t - 3) * SS, fill=(0, 0, 0, 0))
img.resize((w, h), Image.LANCZOS).save(os.path.join(OUT, "skin_card_selected_v2.png"), optimize=True)
print("skin_card_selected_v2")

# screen titles
title("title_levels_v2", "LEVELS", (255, 216, 70))
title("title_closet_v2", "WORM CLOSET", (255, 216, 70))
title("title_settings_screen_v2", "SETTINGS", (255, 216, 70))
