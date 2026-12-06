# Audio, VFX và Haptics

**Trạng thái:** Accepted

## 1. Mục tiêu phản hồi

Phản hồi phải giúp đọc state trước khi trang trí. Người chơi cần phân biệt:

- Move thành công và move bị chặn.
- Ăn táo.
- Rơi và tiếp đất.
- Button được nhấn/nhả.
- Door mở/đóng.
- Hazard, chết và thắng.

## 2. Semantic cue

Domain/Application phát cue semantic:

```text
SnakeMove
MoveBlocked
AppleEaten
RockPushed
EntityLanded
ButtonPressed
DoorOpened
Teleport
Explosion
SnakeDied
LevelWon
```

Audio config ánh xạ cue sang clip, volume, pitch range và cooldown.

## 3. Audio channel

- Music: loop nền.
- Gameplay SFX: move, apple, object.
- UI SFX: click, panel.
- Ambience: tùy theme.

Mỗi channel có mixer group và setting. Master mute không được thay đổi giá trị
setting con; chỉ điều khiển mixer snapshot.

## 4. Chống spam

- Footstep/move cue có cooldown ngắn.
- Nhiều rock landing cùng tick có thể aggregate hoặc giới hạn voice.
- Button chỉ phát khi state đổi.
- Pitch variation nhỏ, deterministic không cần thiết vì audio không ảnh hưởng game.

## 5. VFX

- Apple: squash/pop và particle ngắn.
- Teleport: effect ở entry và exit, không che vị trí kết thúc.
- Hazard: chỉ rõ segment bị tác động.
- Win: celebratory nhưng có thể skip.
- Không dùng particle làm nguồn sự thật cho laser hoặc door state.

## 6. Haptics

| Sự kiện | Cường độ mặc định |
|---|---|
| Move blocked | Light |
| Apple eaten | Light |
| Rock landing | Medium |
| Explosion/death | Heavy |
| Win | Pattern ngắn |

Haptics có toggle riêng và luôn qua `IHapticsService`.

## 7. Accessibility

- Thông tin không chỉ truyền bằng âm thanh hoặc rung.
- Reduced Motion giảm shake, particle và tween overshoot.
- Flash do laser/explosion phải trong giới hạn an toàn.
- Có thể tắt music/SFX/haptics độc lập.

## 8. Nhạc nền V2 (đã triển khai)

Nhạc nền được thay mới hoàn toàn bằng 3 bài đang dùng và 2 bài dự phòng, đặt trong
`Assets/Game/Content/Audio/Music/`.

| File | Bài gốc | Dùng cho |
|---|---|---|
| `bgm_menu.mp3` | Boogie Party | Boot, Home, LevelSelect, Settings, Cosmetics |
| `bgm_gameplay.mp3` | Casa Bossa Nova | Gameplay với nền Frozen Arctic, Desert Sunset, Fairy Forest |
| `bgm_night.mp3` | Aerosol of my Love | Gameplay khi người chơi dùng nền Moonlit Cave |
| `spare_secret_of_tiki_island.mp3` | Secret of Tiki Island | Chưa dùng (dự phòng) |
| `spare_hackbeat.mp3` | Hackbeat | Chưa dùng (dự phòng, có thể hợp chế độ Hard/Challenge) |

Việc gán bài theo màn dựa trên tên bài, chưa nghe thử đối chiếu. Có thể đổi chỗ bài bất kỳ lúc nào.

### 8.1 Quy tắc chọn bài

- `AudioManager.ResolveMusic` chọn bài khi scene được nạp.
- Mọi scene khác Gameplay dùng bài menu, nên nhạc không bị ngắt khi chuyển giữa các màn menu.
- Scene Gameplay dùng `bgm_gameplay`, trừ khi nền đang chọn có id `night` và đã được mở khóa thì dùng `bgm_night`.
- Nếu ô nhạc gameplay hoặc gameplay đêm trong `SoundBank` để trống, tự dùng bài menu thay thế.

### 8.2 Chuyển bài và cài đặt

- Khi bài thay đổi, bài cũ mờ dần và bài mới mờ vào trong 0,8 giây (hai `AudioSource` crossfade).
- Âm lượng nhạc đặt ở `SoundBank.musicVolume` (hiện 0,4). Công tắc Music trong Settings tạm dừng và phát tiếp, không đổi giá trị đã lưu.
- Dữ liệu cấu hình nằm ở `Resources/Audio/SoundBank.asset` (các ô `menuMusic`, `gameplayMusic`, `gameplayNightMusic`).

### 8.3 Import Unity

Các file mp3 nặng 3 đến 10 MB, nên được import với Load Type là Streaming, nén Vorbis, quality 0,6
và không preload để tránh chiếm RAM trên thiết bị di động.

### 8.4 Giấy phép và credits (việc còn lại)

- Tên các bài trùng với thư viện nhạc của Kevin MacLeod (incompetech.com). Thư viện này thường theo
  CC BY 4.0, yêu cầu ghi công tác giả trong game.
- **Việc cần làm:** kiểm tra giấy phép của từng bài, lưu bằng chứng tải (trang tải hoặc hóa đơn),
  và làm màn Credits (ví dụ trong Settings) hiển thị tên bài và tác giả.
- Bảng đối chiếu file và bài gốc cũng được lưu ở `Content/Audio/Music/MUSIC_CREDITS.md`.

### 8.5 Âm thanh hiệu ứng (SFX)

SFX vẫn là các file lấy từ V1 (`Content/Audio/*.ogg`) và tạm giữ nguyên. Trước khi phát hành cần rà lại
giấy phép. Các tiếng nên thay sớm nhất vì có giọng người hoặc nội dung bạo lực: `SCREAM`, `voice1`,
`hurt1`, `Sword Stab (Flesh) 3`. Ba file không cue nào dùng (`Coins_Single_26`, `male angry`, `splat1`)
có thể xóa. Các cue `Purchase`, `Unlock`, `Select` và `Water` đã khai báo nhưng chưa được gọi ở đâu.
