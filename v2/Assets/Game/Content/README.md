# Snake & Apple: Puzzle Adventure (V2) — Game Content & Assets

Tài nguyên hình ảnh, âm thanh và Spine của game, phục vụ tầng **Presentation**. Chỉ asset được scene tham chiếu và mọi thứ trong `Assets/Game/Resources/` mới vào bản build; file nằm lẻ trong `Content/` mà không ai tham chiếu thì không làm APK nặng thêm.

## 1. Cấu trúc thư mục

```text
Assets/Game/Content/
├── Audio/            SFX (OGG) và Music/ (nhạc nền MP3 + MUSIC_CREDITS.md)
├── AppleWorm/        aw-levels.json (dữ liệu level cũ; level đang dùng nằm ở Resources/Levels)
├── BlockSkins/       Dữ liệu skin khối gạch (Default)
├── Shaders/          Shader Spine
├── Spine/            SnakeHead: đầu rắn Spine 4.1
├── SpriteAtlases/    Atlas sprite (Blocks)
└── Sprites/
    ├── Snake/        Thân, góc, đuôi rắn; Skins/ (mỗi skin một thư mục), LegacyDemo, Cat
    ├── Blocks/       Khối tường: LegacyDefault, Skins (Ice, Sandstone, Volcano...) — xem Blocks/README.md
    ├── Items/        Táo thường (apple_normal), táo VIP (apple_vip), Effects/
    ├── Environment/  Cổng thoát (exit_portal, exit_portal_rays, exit_portal_frame), khối tường cũ
    ├── Movables/     Đá (rock*), bom (bomb, bomb_explosion)
    ├── Mechanics/    Gai, mạng nhện, cửa + khóa, nút sàn, laser, bệ trượt, axit, cổng dịch chuyển (gate/core/light)
    └── UI/           Nút, icon, panel, nền... — xem UI/README.md
```

Dữ liệu chạy lúc game (luôn vào build) nằm ở `Assets/Game/Resources/`: `Audio` (SoundBank), `BlockSkins`, `ItemSkins`, `Levels`, `SnakeSkins`, `Spine`, `Themes`.

## 2. Quy ước

- Tên file `snake_case` chữ thường, tiền tố theo loại (`btn_`, `icon_`, `bg_`...). Nút V2 có chữ in sẵn: `btn_<nơi dùng>_<tên>_v2`.
- Mỗi file đi cùng `.meta`; di chuyển file phải di chuyển cả `.meta` (giữ GUID, scene không hỏng). Nên di chuyển trong Unity.
- Sprite mặc định: `Texture Type = Sprite (2D and UI)`, `Pixels Per Unit = 100`, tắt mipmap. Ảnh nút UI hiển thị nhỏ nên giảm `Max Size` (ví dụ 512) để nhẹ build.
- Nhạc nền: xem `Audio/Music/MUSIC_CREDITS.md` (nguồn, giấy phép, bài dùng cho scene nào). Màn Credits trong Settings phải khớp file này.
- Bố cục UI và nguồn gốc sprite V1: `Sprites/UI/README.md`. Cách vẽ từng object trên bàn cờ: `Doc/02-Architecture/06-gameplay-objects-and-skins.md`.
