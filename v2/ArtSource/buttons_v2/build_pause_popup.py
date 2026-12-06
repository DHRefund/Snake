"""Assets for the redesigned Pause popup (V2)."""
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


T = lambda s, h=0.46: ("text", s, h)
I = lambda fn, size=0.62, w=1.0, **kw: ("icon", fn, size, kw, w)
ROUND = (160, 160)

# card (9-sliced in Unity)
btn("popup_card_v2", (300, 300), "cream", "rrect", [], radius=64, lip=18, stitch=False, gloss=False, ticks=False)
# header badge
btn("popup_badge_pause_v2", (200, 200), "yellow", "circle", [[I(icon_pause, 0.5)]])
# main actions
btn("btn_pause_resume_v2", (560, 200), "green", "rrect", [[I(icon_play, 0.42, 0.9), T("RESUME", 0.44)]], radius=60)
btn("btn_pause_restart_v2", (400, 170), "orange", "rrect", [[I(icon_restart, 0.48, 1.05), T("RESTART", 0.36)]])
btn("btn_pause_home_v2", (400, 170), "blue", "rrect", [[I(icon_home, 0.48, 1.05), T("HOME", 0.36)]])
# round quick toggles (on = coloured, off = grey + slash)
for key, fn, size in [("music", icon_music, 0.52), ("sound", icon_speaker, 0.56), ("vibrate", icon_phone_vibrate, 0.58)]:
    btn(f"btn_round_{key}_on_v2", ROUND, "blue", "circle", [[I(fn, size)]])
    btn(f"btn_round_{key}_off_v2", ROUND, "gray", "circle", [[I(with_slash(fn), size)]])
btn("btn_round_settings_v2", ROUND, "yellow", "circle", [[I(icon_gear, 0.54)]])
btn("btn_round_close_v2", ROUND, "red", "circle", [[I(icon_x, 0.46)]])

# title + chip
img = text_image("PAUSED", 96)
img.save(os.path.join(OUT, "title_paused_v2.png"), optimize=True)
print("title_paused_v2", img.size)
flat_pill(120, 64, (244, 226, 196)).save(os.path.join(OUT, "chip_v2.png"), optimize=True)
print("chip_v2")
