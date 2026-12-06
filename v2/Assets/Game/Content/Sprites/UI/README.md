# UI Sprites

Sprite dùng cho màn hình UI. Màn Boot dùng bộ asset riêng của dự án (không lấy từ V1):
`Branding/logo_main`, `Branding/studio_lumora` (splash hãng Lumora Studio), `Progress/progress_track` và `progress_fill`
(capsule 3-slice, 200 ppu, border 64/52 px), `ButtonsV2/btn_retry_v2`. Các scene khác vẫn vẽ bằng shape
code-native (`UiSceneGenerator`). Bản gốc độ phân giải cao của asset Boot nằm ở `v2/ArtSource/boot/`.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `Backgrounds/` | Nền toàn màn hình, tự vẽ mới (portrait ~941×1672): bg_boot, bg_home, bg_ice, bg_desert, bg_forest, bg_night |
| `Branding/` | Logo game, logo rắn, logo táo |
| `ButtonsV2/` | **Bộ nút đang dùng.** Vẽ bằng code (nguồn ở `v2/ArtSource/buttons_v2/`), cắt sát viền, 15 đến 75 KB mỗi file |
| `Buttons/` | Nút cũ (V1 và bản `_v2` nặng ~1 MB). Scene không còn dùng, giữ lại để tham khảo |
| `PopupV2/` | Popup Gameplay V2 (Pause, Settings, Confirm, Win, Lose): thẻ kem `popup_card_v2` (9-slice, border 100), huy hiệu tròn `popup_badge_*_v2`, tiêu đề in sẵn `title_*_v2`, chip `chip_v2` / `chip_gold_v2` (9-slice, border 30), tia sáng `popup_rays_v2` (xoay bằng `UiSpin`). Nguồn: `v2/ArtSource/buttons_v2/build_pause_popup.py`, `build_popups.py` |
| `Cosmetics/` | Khung ô skin, nút giá, dấu đã chọn |
| `Currency/` | Coin và khung hiển thị coin |
| `Icons/` | Icon nhỏ đặt trên nút hoặc thanh |
| `Panels/` | Khung nền popup |
| `Progress/` | Thanh tiến trình (track + fill) |
| `Ribbons/` | Ruy-băng Win / Lose |

## Quy ước

- Tên file `snake_case` chữ thường, tiền tố theo loại: `btn_`, `icon_`, `bg_`, `coin_`.
- Mỗi sprite đi cùng `.meta`; di chuyển file phải di chuyển cả `.meta` (giữ GUID).
- Code Editor nạp sprite theo đường dẫn đầy đủ; đổi vị trí file phải sửa `UiSceneGenerator`.
- Nút cần co giãn đặt `spriteBorder` rồi dùng `Image.Type.Sliced`.
- File V1 cũ chưa đổi tên (`btn_CANCEL`, `btn_OK`, `btn_NEXT`, `btn_GET_COIN`) để giữ GUID; file mới dùng chữ thường.
- Nút V2 có chữ hoặc biểu tượng in sẵn trong ảnh đặt tên `btn_<nơi dùng>_<tên>_v2` (xem bảng dưới). Ảnh trong `ButtonsV2/` cắt sát (viền trong suốt ~3%), nên kích thước trong scene gần bằng phần nhìn thấy và cũng là vùng bấm.
- `ButtonsV2/` còn có nút trống để code ghi chữ: `btn_blank_wide_<màu>_v2` (512×200), `btn_blank_square_<màu>_v2` (256×256), `btn_blank_pill_orange_v2`.
- Các nút V1 không còn dùng đã xóa: `btn_MOVE`, `btn_MOVE 1`, `btn_SETTINGS`, `btn_challenge_mode`, `btn_hint 1`, `btn_no_ads`, `btn_shop`, `btn_skin`. Cần lại thì lấy từ git.

## Nút V2 (chữ/biểu tượng in sẵn)

| Ảnh | Dùng ở |
|---|---|
| `btn_home_play_v2`, `btn_home_levels_v2`, `btn_home_shop_v2` | Home: Play, Levels, Shop |
| `btn_settings_v2` | Home: nút Settings |
| `btn_back_v2` | Nút Back ở Settings, LevelSelect, Cosmetics, nút đóng Credits |
| `btn_dpad_up_v2`, `btn_dpad_left_v2`, `btn_dpad_right_v2`, `btn_dpad_down_v2` | Gameplay: D-pad xếp 3 hàng chữ thập |
| `btn_win_next_v2`, `btn_win_watch_ad_v2`, `btn_win_levels_v2`, `btn_win_home_v2` | Popup thắng |
| `btn_lose_undo_v2`, `btn_lose_restart_v2`, `btn_lose_home_v2` | Popup thua |
| `btn_lose_tryagain_v2` | Popup thua: biển tiêu đề TRY AGAIN (thay ribbon, không phải nút) |
| `btn_settings_music_v2`, `btn_settings_sound_v2`, `btn_settings_vibration_v2` | Settings (màn riêng + popup Pause): trạng thái BẬT của Music, Sound effects, Haptics |
| `btn_settings_off_v2` | Settings: trạng thái TẮT dùng chung cho 3 công tắc trên |
| `btn_levels_prev_v2`, `btn_levels_next_v2` | LevelSelect: nút chuyển trang PREV / NEXT |
| `btn_level_completed_v2` (ngọc lam), `btn_level_available_v2` (xanh lá), `btn_level_locked_v2` (xám, ổ khóa) | LevelSelect: ô level đã qua / đang mở / bị khóa. Đã cắt viền trong suốt, 256 px; bản gốc ở `v2/ArtSource/level_buttons/` |
| `btn_levels_tab_v2` | LevelSelect: 3 tab NORMAL / HARD / CHALLENGE (nút vàng trơn, chữ do code ghi; trạng thái bằng tint) |
| `btn_pause_v2`, `btn_pause_resume_v2` | Gameplay: nút Pause, popup Pause: RESUME |
| `btn_pause_back_v2` | Popup Settings nhanh: BACK |
| `btn_confirm_stay_v2`, `btn_confirm_home_v2` | Popup rời level: KEEP PLAYING / LEAVE TO HOME |
| `btn_toggle_on_v2`, `btn_toggle_off_v2` | Settings: công tắc Reduced motion (ON / OFF in sẵn) |
| `btn_select_level_v2` | Gameplay: nền xanh trống của nút Restart / Hint / Undo (icon đặt lên trên) |
| `btn_retry_v2` | Boot: RETRY |
| `btn_cancel_v2`, `btn_get_coin_v2`, `btn_ok_v2`, `btn_next_v2`, `btn_clear_level_v2` | Chưa dùng, thay cho các nút V1 cùng tên |

Tất cả ảnh trong bảng trên nằm trong `ButtonsV2/` (bản cũ cùng tên vẫn còn ở `Buttons/`).

## Nguồn gốc (V1 AssetRipper)

Toàn bộ sprite được lấy từ `SnakeApple_ExportedProject/.../Texture2D`. Chưa qua review license
(xem roadmap M8). Cần thay bằng asset tự sản xuất hoặc có giấy phép trước khi phát hành.

| V2 | V1 |
|---|---|
| `Branding/logo_main` | `logo` |
| `Buttons/btn_level` | `btn_LEVEL` |
| `Icons/icon_settings` | `icon_SETTINGS` |
| `Icons/icon_skin` | `icon_skin` |
| `Icons/icon_shop` | `icon_shop_skin` |
| `Icons/icon_home` | `icon_HOME` |
| `Panels/box_popup` | `box_POPUP` (border 60 đặt thủ công) |
| `Panels/box_endgame_win` | `box_Endgame_WIN` (border 60) |
| `Panels/box_endgame_lose` | `box_endgame_LOSE` (border 60) |
| `Characters/endgame_worm_win` | `endgame_worm_WIN` |
| `Buttons/btn_green` | `btn_AD` (nút xanh lá trống, dùng cho Watch Ad) |
| `Icons/icon_return` | `icon_RETURN` |
| `Buttons/btn_toggle_on` | `btn_ON` (chỉ còn dùng cho Reduced motion) |
| `Buttons/btn_toggle_off` | `btn_OFF` (chỉ còn dùng cho Reduced motion) |
| `Icons/icon_music_on` | `icon_music_ON` (không còn dùng, thay bằng nút V2) |
| `Icons/icon_music_off` | `icon_music_OFF` (không còn dùng, thay bằng nút V2) |
| `Icons/icon_sound_on` | `icon_sound_ON` (không còn dùng, thay bằng nút V2) |
| `Icons/icon_sound_off` | `icon_sound_OFF` (không còn dùng, thay bằng nút V2) |
| `Icons/icon_vibration_on` | `icon_vibration_ON` (không còn dùng, thay bằng nút V2) |
| `Icons/icon_vibration_off` | `icon_vibration_OFF` (không còn dùng, thay bằng nút V2) |
| `Cosmetics/skin_card` | `box_shop_skin` |
| `Cosmetics/skin_card_selected` | `box_selected_skin` |
| `Cosmetics/btn_skin_free` | `btn_free` |
| `Cosmetics/btn_skin_price` | `btn_price` |
| `Cosmetics/icon_skin_selected` | `icon_selected_skin` |
| `Icons/icon_dpad_arrow` | `icon_MOVE` |
| `Icons/icon_restart` | `icon_RESET` |
| `Icons/icon_hint` | `icon_hint` |
| `Icons/icon_undo` | `icon_undo` |
| `Icons/badge_count` | `box_hint_number` |
| `Currency/coin` | `coin` |
| `Currency/coin_pill` | `box_COIN_0` |

`home.png` của V1 là sprite atlas (2048×2048) chứa nhiều mảnh nhân vật, không phải ảnh màn Home,
nên không mang sang.
