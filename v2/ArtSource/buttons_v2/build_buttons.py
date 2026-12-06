import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from btnkit import *

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
ONLY = sys.argv[2].split(",") if len(sys.argv) > 2 else None
os.makedirs(OUT, exist_ok=True)

SQ = (256, 256)
BIG = (384, 384)
WIDE = (512, 200)

T = lambda s, h=0.46: ("text", s, h)
I = lambda fn, size=0.62, w=1.0, **kw: ("icon", fn, size, kw, w)

CATALOG = [
    # name, size, theme, shape, rows, extra
    # --- navigation / hud (square icons) ---
    ("btn_back_v2", SQ, "yellow", "rrect", [[I(icon_arrow, 0.6, dir="left")]], {}),
    ("btn_pause_v2", SQ, "yellow", "rrect", [[I(icon_pause, 0.56)]], {}),
    ("btn_settings_v2", SQ, "yellow", "rrect", [[I(icon_gear, 0.6)]], {}),
    ("btn_cancel_v2", SQ, "red", "rrect", [[I(icon_x, 0.56)]], {}),
    ("btn_get_coin_v2", SQ, "green", "rrect", [[I(icon_plus, 0.56)]], {}),
    # --- dpad ---
    ("btn_dpad_up_v2", SQ, "blue", "circle", [[I(icon_triangle, 0.5, dir="up")]], {}),
    ("btn_dpad_down_v2", SQ, "blue", "circle", [[I(icon_triangle, 0.5, dir="down")]], {}),
    ("btn_dpad_left_v2", SQ, "blue", "circle", [[I(icon_triangle, 0.5, dir="left")]], {}),
    ("btn_dpad_right_v2", SQ, "blue", "circle", [[I(icon_triangle, 0.5, dir="right")]], {}),
    # --- settings ---
    ("btn_settings_music_v2", SQ, "blue", "rrect", [[I(icon_music, 0.6)]], {}),
    ("btn_settings_sound_v2", SQ, "blue", "rrect", [[I(icon_speaker, 0.64)]], {}),
    ("btn_settings_vibration_v2", SQ, "blue", "rrect", [[I(icon_phone_vibrate, 0.66)]], {}),
    ("btn_settings_off_v2", SQ, "gray", "rrect", [[T("OFF", 0.36)]], {}),
    ("btn_toggle_on_v2", SQ, "green", "rrect", [[T("ON", 0.36)]], {}),
    ("btn_toggle_off_v2", SQ, "gray", "rrect", [[T("OFF", 0.36)]], {}),
    # --- home ---
    ("btn_home_play_v2", (512, 230), "green", "rrect", [[T("PLAY", 0.5)]], {"radius": 70}),
    ("btn_home_levels_v2", BIG, "blue", "rrect", [[T("LEVEL", 0.24)]], {}),
    ("btn_home_shop_v2", BIG, "pink", "rrect", [[I(icon_shop, 0.5)], [T("SHOP", 0.22)]], {}),
    # --- level select ---
    ("btn_level_available_v2", SQ, "green", "rrect", [], {"stitch": False}),
    ("btn_level_completed_v2", SQ, "teal", "rrect", [], {"stitch": False}),
    ("btn_level_locked_v2", SQ, "gray", "rrect", [[I(icon_lock, 0.5)]], {"stitch": False}),
    ("btn_select_level_v2", SQ, "blue", "rrect", [], {}),
    ("btn_clear_level_v2", SQ, "blue", "rrect", [[I(icon_check, 0.56)]], {}),
    ("btn_levels_next_v2", WIDE, "green", "rrect", [[T("NEXT"), I(icon_chevron, 0.42, 0.75, dir="right")]], {}),
    ("btn_levels_prev_v2", WIDE, "yellow", "rrect", [[I(icon_chevron, 0.42, 0.75, dir="left"), T("PREV")]], {}),
    ("btn_levels_tab_v2", WIDE, "yellow", "rrect", [], {}),
    # --- lose ---
    ("btn_lose_home_v2", WIDE, "yellow", "rrect", [[T("HOME")]], {}),
    ("btn_lose_restart_v2", WIDE, "yellow", "rrect", [[T("RESTART")]], {}),
    ("btn_lose_undo_v2", WIDE, "yellow", "rrect", [[T("UNDO")]], {}),
    ("btn_lose_tryagain_v2", WIDE, "wood", "banner", [[T("TRY AGAIN", 0.44)]], {"stitch": False, "ticks": False}),
    # --- pause / confirm ---
    ("btn_pause_resume_v2", WIDE, "green", "rrect", [[T("RESUME")]], {}),
    ("btn_pause_back_v2", WIDE, "yellow", "rrect", [[T("BACK")]], {}),
    ("btn_confirm_stay_v2", WIDE, "green", "rrect", [[T("KEEP PLAYING", 0.4)]], {}),
    ("btn_confirm_home_v2", WIDE, "yellow", "rrect", [[T("LEAVE TO HOME", 0.4)]], {}),
    # --- win ---
    ("btn_win_home_v2", WIDE, "yellow", "rrect", [[T("HOME")]], {}),
    ("btn_win_levels_v2", WIDE, "yellow", "rrect", [[T("LEVELS")]], {}),
    ("btn_win_next_v2", WIDE, "green", "rrect", [[T("NEXT LEVEL", 0.42)]], {}),
    ("btn_win_watch_ad_v2", WIDE, "green", "rrect", [[T("WATCH AD +50", 0.4)]], {}),
    # --- generic text buttons (replacing V1 OK / NEXT / RETRY) ---
    ("btn_ok_v2", WIDE, "green", "rrect", [[T("OK")]], {}),
    ("btn_next_v2", WIDE, "yellow", "rrect", [[T("NEXT")]], {}),
    ("btn_retry_v2", (512, 170), "orange", "rrect", [[T("RETRY")]], {"radius": 80}),
]

# --- blank bases for runtime labels ---
for th in ["yellow", "green", "blue", "red", "gray", "orange"]:
    CATALOG.append((f"btn_blank_wide_{th}_v2", WIDE, th, "rrect", [], {}))
    CATALOG.append((f"btn_blank_square_{th}_v2", SQ, th, "rrect", [], {}))
CATALOG.append(("btn_blank_pill_orange_v2", (512, 170), "orange", "rrect", [], {"radius": 80}))

for name, (w, h), theme, shape, rows, extra in CATALOG:
    if ONLY and name not in ONLY:
        continue
    t0 = time.time()
    b = Button(w, h, theme=theme, shape=shape, **extra).body()
    if rows:
        b.content(rows)
    img = b.finish()
    p = os.path.join(OUT, name + ".png")
    kb = save_png(img, p) / 1024
    print(f"{name:32s} {w}x{h} {kb:5.1f}KB {time.time()-t0:4.1f}s", flush=True)
