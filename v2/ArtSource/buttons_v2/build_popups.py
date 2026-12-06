"""Assets for the Win / Lose / Confirm / Settings popups (V2). Pause popup: build_pause_popup.py."""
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


T = lambda s, h=0.46: ("text", s, h)
I = lambda fn, size=0.62, w=1.0, **kw: ("icon", fn, size, kw, w)
BADGE = (200, 200)
MAIN = (560, 200)
SIDE = (400, 170)

# badges
btn("popup_badge_win_v2", BADGE, "yellow", "circle", [[I(icon_star_white, 0.56)]])
btn("popup_badge_lose_v2", BADGE, "red", "circle", [[T("!", 0.5)]])
btn("popup_badge_confirm_v2", BADGE, "orange", "circle", [[T("?", 0.5)]])
btn("popup_badge_settings_v2", BADGE, "blue", "circle", [[I(icon_gear, 0.54)]])
rays_image(256).save(os.path.join(OUT, "popup_rays_v2.png"), optimize=True)
print("popup_rays_v2")

# titles
title("title_win_v2", "LEVEL COMPLETE!", (255, 216, 70))
title("title_lose_v2", "TRY AGAIN", (255, 128, 104))
title("title_confirm_v2", "LEAVE LEVEL?", (255, 190, 70))
title("title_settings_v2", "SETTINGS", (120, 206, 255))

# chips
flat_pill(120, 64, (255, 234, 166)).save(os.path.join(OUT, "chip_gold_v2.png"), optimize=True)

# win
btn("btn_win_next_v2", MAIN, "green", "rrect", [[T("NEXT LEVEL", 0.4), I(icon_play, 0.4, 0.9)]], radius=60)
btn("btn_win_watch_ad_v2", (520, 170), "pink", "rrect", [[I(icon_video, 0.46, 1.2), T("WATCH AD +50", 0.34)]])
btn("btn_win_levels_v2", SIDE, "yellow", "rrect", [[I(icon_grid, 0.44, 1.2), T("LEVELS", 0.36)]])
# lose
btn("btn_lose_undo_v2", MAIN, "green", "rrect", [[I(icon_undo, 0.46, 1.0), T("UNDO", 0.44)]], radius=60)
# confirm
btn("btn_confirm_stay_v2", MAIN, "green", "rrect", [[I(icon_play, 0.38, 0.9), T("KEEP PLAYING", 0.36)]], radius=60)
btn("btn_confirm_home_v2", SIDE, "red", "rrect", [[I(icon_home, 0.48, 1.2), T("LEAVE", 0.38)]])
# settings
btn("btn_done_v2", SIDE, "green", "rrect", [[I(icon_check, 0.46, 1.15), T("DONE", 0.38)]])
