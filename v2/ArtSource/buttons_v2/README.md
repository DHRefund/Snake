# Bộ nút V2 (vẽ bằng code)

Toàn bộ ảnh trong `Assets/Game/Content/Sprites/UI/ButtonsV2/` được sinh ra từ thư mục này.

- `btnkit.py`: bộ vẽ dùng chung (thân nút, viền, đáy 3D, chỉ khâu, đốm bóng, icon, chữ).
- `build_buttons.py`: danh sách nút. Mỗi dòng gồm tên, kích thước, màu, hình dạng và nội dung.
- `sheet.py`: ghép ảnh xem trước toàn bộ nút.
- `fonts/LilitaOne-Regular.ttf`: font chữ trên nút (SIL Open Font License, xem `fonts/OFL.txt`).

Cần Python 3 với `pillow`, `numpy`, `scipy`.

```
python build_buttons.py <thư mục xuất>                    # vẽ tất cả
python build_buttons.py <thư mục xuất> btn_ok_v2,btn_next_v2   # chỉ vẽ một số nút
python sheet.py <thư mục xuất> preview.png
```

Vẽ xong thì chép các PNG vào `ButtonsV2/` (ghi đè file cũ để giữ `.meta`/GUID). Mỗi file khoảng 15 đến 75 KB;
nếu file vượt 100 KB, `save_png` tự giảm xuống 256 màu.

Thêm nút mới: thêm một dòng vào `CATALOG` trong `build_buttons.py`. Màu nằm ở `THEMES` trong `btnkit.py`
(yellow, green, blue, pink, red, gray, teal, orange, wood). Icon có sẵn: `icon_arrow`, `icon_triangle`,
`icon_chevron`, `icon_gear`, `icon_pause`, `icon_music`, `icon_speaker`, `icon_phone_vibrate`, `icon_x`,
`icon_plus`, `icon_check`, `icon_lock`, `icon_shop`.
