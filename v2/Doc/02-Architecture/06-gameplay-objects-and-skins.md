# Gameplay Objects & Skins Architecture

## 1. Mục tiêu và Nguyên tắc Thiết kế
Presentation layer của game áp dụng mô hình Skin-driven (tương tự `AutotileBlockSkin` và `SnakeSpriteSkin`):
1. **Zero Domain coupling**: Domain/Logic không phụ thuộc bất kỳ class UnityEngine hay Sprite nào. Logic quản lý các cell bằng mã ký tự (`'2'`, `'8'`, `'X'`, `'g'`, `'h'`, `'i'`, `'j'`, `'6'`, `'A'`, v.v.) và state dictionary (`Movables`, `Doors`, `SlidePlatforms`).
2. **Skin ScriptableObject (`GameplayItemSkin`)**: Tập trung quản lý toàn bộ sprite tài nguyên của các object trên board (thức ăn, exit portal, chướng ngại vật, movables, cơ chế).
3. **Asset Resource Lazy Loading**: Nếu scene chưa serialize reference trong editor, `GameplayScreenController.EnsureItemSkin()` tự động nạp từ `Resources/ItemSkins/DefaultItemSkin`.
4. **Fallback an toàn**: Nếu một sprite chưa được gán, hệ thống tự động fallback về màu solid và label text chuẩn, không gây crash hoặc lỗi null ref.

---

## 2. Bảng Phân bố Ký tự & Sprites

| Ký tự / Loại | Tên Object | Tệp Sprite V2 | Xoay / Visual State |
| :--- | :--- | :--- | :--- |
| `'2'` | Táo thường | `Items/apple_normal.png` | Centered, preserve aspect |
| `'8'` | Táo VIP / Vàng | `Items/apple_vip.png` | Centered, preserve aspect |
| `'X'` (Mở) | Cổng Exit mở | `Environment/exit_portal.png` | `Color.white` |
| `'X'` (Khóa) | Cổng Exit khóa | `Environment/exit_portal.png` | Tint xám mờ (`0.5, 0.5, 0.55, 0.9`) |
| `'g'` | Gai nhọn (Lên) | `Mechanics/spike.png` | Xoay 0° |
| `'h'` | Gai nhọn (Phải) | `Mechanics/spike.png` | Xoay 270° (-90°) |
| `'i'` | Gai nhọn (Xuống) | `Mechanics/spike.png` | Xoay 180° |
| `'j'` | Gai nhọn (Trái) | `Mechanics/spike.png` | Xoay 90° |
| `'6'` | Vũng axit độc | `Mechanics/toxic_acid.png` | Centered |
| `'A'` | Mạng nhện | `Mechanics/spider_net.png` | Centered |
| `MovableKind.Rock` | Tảng đá đẩy | `Movables/rock.png` | Centered (che hazard bên dưới) |
| `MovableKind.Bomb` | Quả bom TNT | `Movables/bomb.png` | Centered |
| `SlidePlatform` | Thanh trượt | `Mechanics/slide_platform.png` | Centered theo vị trí hiện tại |
| `LMNOQRST` | Nút sàn | `button_floor_released.png` / `button_floor_pressed.png` | Đổi sprite theo trạng thái `IsButtonPressed` |
| `lmno` (Đóng) | Cửa chặn | `door_bar_blue.png` / `door_bar_green.png` / `door_lock.png` | Hiển thị thanh chắn khi đóng |
| `ceCE` / `dfDF` | Cổng dịch chuyển | `teleport_gate_blue.png` / `teleport_gate_orange.png` | Xanh dương / Cam |
| `qrst` | Súng laser | `Mechanics/laser_gun.png` | Centered |
| `'k'` | Công tắc kích nổ | `Mechanics/bomb_remote.png` | Centered |

---

## 3. Cấu trúc Lớp Hiển thị (`ObjectVisual`)
Trong mỗi cell UI của `BoardGrid`:
- `cellImages[position]` (Image gốc của Cell): Đặt `color = Color.clear` khi có sprite object để tránh lộ background màu placeholder.
- `cellLabels[position]` (Text): Xóa rỗng text ("APPLE", "EXIT", v.v.).
- `ObjectVisual` (Child RectTransform + Image):
  - Pivot: `(0.5, 0.5)`
  - Anchor: `(0.5, 0.5)`
  - Size: Fit theo `cellSize` với `preserveAspect = true`.
  - Local Rotation: Xoay theo góc hướng (cho các loại gai `'g', 'h', 'i', 'j'`).
  - Khi cell trở thành ô trống (ăn táo, dời đá), `SetCell` tự động destroy `ObjectVisual` để không để lại bóng ma đồ họa.

---

## 4. Kiến trúc Snake Skin (`SnakeSpriteSkin`) & Tiêu chuẩn Thiết kế Asset (Clean-Room)

### 4.1. Tiêu chuẩn Kích thước & Lưới (Figma ➔ Unity)
Để đảm bảo hiển thị sắc nét trên màn hình Retina/High-DPI và tương thích tuyệt đối với hệ thống Autotile Block `256 × 256 px`:
- **Canvas / Bounding Box**: Cố định `256 × 256 px` cho toàn bộ các frame, nền trong suốt (Transparent PNG 32-bit).
- **Pivot Point**: Chính giữa `(0.5, 0.5)`. Khi xoay 0°, 90°, 180°, 270°, sprite không bao giờ bị lệch tâm khỏi ô lưới.
- **Hệ thống Viền (Border Outline)**: Độ dày chuẩn `8 px` ở mỗi mép ngoài. Viền được dựng bằng filled shape/contour hình học (thay vì vector stroke thông thường) để dễ dàng tùy biến màu viền cho các skin khác nhau.
- **Không áp đặt Highlight cố định**: Lớp ruột bên trong để mở linh hoạt, mỗi theme skin tự do phối màu (màu phẳng, gradient, vân sọc, bóng sáng).

### 4.2. Bộ 4 Sprite Nền tảng
Mỗi bộ Skin rắn hoàn chỉnh bao gồm tối thiểu 4 frame cơ bản:

1. **`Snake_[Theme]_Head.png` (Đầu rắn)**:
   - Cổ nối (bên Trái `X = 0`): Phẳng lì, cao `256 px`, không có viền trái để nối khít 100% với thân.
   - Mõm trước (bên Phải `X = 256`): Bo tròn 2 góc Top-Right & Bottom-Right với bán kính `R = 80 px`.
   - Viền `8 px` chạy dọc mép trên, mép dưới và ôm trọn cung tròn mõm trước.
   - Gương mặt Chibi: Đôi mắt to tròn, má hồng, tai hoặc sừng (nằm trong ranh giới `256 × 256`).
   - Xoay hướng & Lật gương: Khi bò sang Phải (0°), Lên (+90°), Xuống (-90°). Riêng khi bò sang Trái, renderer áp dụng Lật ngang (`scale.x = -1, rotation = 0°`) để tai và mắt luôn ngửa lên trên tự nhiên, không bị lộn ngược đỉnh đầu cắm xuống sàn.

2. **`Snake_[Theme]_Body.png` (Thân thẳng)**:
   - Kích thước `256 × 256 px`, nối thẳng từ Trái sang Phải.
   - Viền trên: `X = 0..256, Y = 0..8` (dày 8px).
   - Viền dưới: `X = 0..256, Y = 248..256` (dày 8px).
   - Hai cạnh Trái và Phải hở hoàn toàn để kết nối liền mạch với các đốt thân kế tiếp.

3. **`Snake_[Theme]_Corner.png` (Khúc cua 90°)**:
   - Kích thước `256 × 256 px`, dùng cho mọi góc rẽ (Unity tự động xoay 4 góc bằng `CornerRotation`).
   - Cung bo góc ngoài (Top-Left): Bo tròn bán kính `R = 80 px` (hoặc `96 px`), viền ngoài dày `8 px`.
   - Cạnh Phải và Cạnh Dưới: Phẳng lì, màu thân ruột hở để tiếp giáp thẳng với đốt thân dọc và đốt thân ngang.
   - Quy tắc xoay góc (`CornerRotation`):
     - `0°`: Nối Phải (`1, 0`) & Dưới (`0, -1`) — cùi chỏ ngoài ở Top-Left.
     - `+90°`: Nối Trên (`0, 1`) & Phải (`1, 0`) — cùi chỏ ngoài ở Bottom-Left.
     - `180°`: Nối Trái (`-1, 0`) & Trên (`0, 1`) — cùi chỏ ngoài ở Bottom-Right.
     - `-90°`: Nối Dưới (`0, -1`) & Trái (`-1, 0`) — cùi chỏ ngoài ở Top-Right.

4. **`Snake_[Theme]_Tail.png` (Đuôi rắn)**:
   - Khớp nối thân (bên Phải `X = 256`): Phẳng lì, cao `256 px`, ăn khớp với thân thẳng.
   - Chóp đuôi (bên Trái `X = 0`): Bo tròn 2 góc Top-Left & Bottom-Left với bán kính `R = 80 px`, để lại đoạn thẳng ở giữa `96 px` tạo dáng đuôi Chibi mập mạp.
   - Viền `8 px` ôm quanh chóp đuôi và chạy thẳng ở 2 mép trên/dưới.

### 4.3. Danh mục Tài nguyên ScriptableObject
- **`Assets/Game/Resources/SnakeSkins/CatSnakeSkin.asset`** (Default Production Skin):
  - Theme: Rắn Mèo Chibi (`Snake_Cat`) màu be, sọc tím than, tai vểnh, biểu cảm mắt híp cười.
  - Cấu hình: `HeadWidthInCells = 1`, `HeadHeightInCells = 1`, 1 phase cho Body, Corner, Tail.
- **`Assets/Game/Resources/SnakeSkins/LegacyV1SnakeSkin.asset`** (Demo V1 Reference):
  - Theme: Rắn cam nguyên bản V1 (1.71 cell head, 8 crawling phases).

### 4.4. Tích hợp Runtime
`GameplayScreenController.EnsureSnakeSkin()` (và rắn ở màn Home) gọi `SnakeSkinCatalog.ResolveSelectedSkin()`:
- Save lưu **id** skin (`LocalProfileStore.SelectedSkinId`, key `profile.cosmetics.selectedSkinId`), không lưu index.
- Cài mới: `LocalProfileStore.DefaultSkinId` = `classic`.
- Id không còn trong catalog → skin mặc định → skin dùng được đầu tiên → `DefaultSnakeSkinResource`.
- Skin giá 0 thuộc về mọi người; skin trả coin lưu ở `profile.cosmetics.skinById.<id>.unlocked`.

---

## 5. Kiến trúc Hybrid: Spine Head + Grid Sprite Body & Tail (Chuẩn VIP ADR-007)

Nhằm đảm bảo visual đạt chuẩn xuất sắc (ngang hoặc vượt V1) mà vẫn giữ hiệu năng siêu nhẹ và dễ mở rộng, V2 chính thức áp dụng mô hình kiến trúc Hybrid:

### 5.1. Phân chia Trách nhiệm Kiến trúc
1. **Đầu rắn (Head Visual)**:
   - Sử dụng **Spine 2D Runtime** (`SkeletonGraphic` hoặc `SkeletonAnimation`) gắn trực tiếp trên ô đầu rắn.
   - Điều khiển bằng component `SnakeSpineHead`.
   - Sử dụng khung xương đa dụng 132 bones từ `skeleton_1.json` để thực hiện biến dạng lưới mềm (mesh deformation): phồng má khi nhai, há to mồm khi thèm táo, đảo mắt, chớp mắt, choáng khi va tường.
2. **Thân và Đuôi (Body & Tail Visual)**:
   - Sử dụng **2D UI Image / SpriteRenderer** sắp xếp trực tiếp theo grid cell của `boardGrid`.
   - Mỗi đốt là 1 GameObject đơn giản có component `Image` hoặc `SpriteRenderer`.
   - Định hướng và xoay góc ($0^\circ, 90^\circ, 180^\circ, 270^\circ$) bằng code thông qua vector giữa đốt trước và đốt sau (`previous` và `next`).

### 5.2. Danh sách 12 Animation Spine & Trigger Máy Trạng thái (FSM)
| Animation | Mục đích biểu cảm | Điều kiện kích hoạt trong V2 |
| :--- | :--- | :--- |
| `idle_1` / `idle_2` | Đứng thở, thỉnh thoảng chớp mắt | Trạng thái nghỉ mặc định (loop = true) |
| `open_mouth` | Há to mồm chuẩn bị đớp mồi | Khi ô lân cận theo hướng di chuyển là Quả Táo (`'2'` hoặc `'8'`) |
| `eating` | Phồng má nhai nhóp nhép | Ngay sau khi nuốt táo thành công |
| `hit_wall` | Choáng váng, mắt nheo, má giật | Khi người chơi bấm đi vào tường/chướng ngại vật bị từ chối (`BumpHead`) |
| `die` / `end_lose` | Nhắm mắt, thè lưỡi ngoẹo đầu | Khi rơi vào bẫy gai (`'g'..'j'`), axit (`'6'`) hoặc rơi ra khỏi map |
| `win` / `end_win` | Cười híp mắt, nhe răng vui sướng | Khi toàn bộ thân rắn đã chui vào cổng Exit Portal (`'X'`) |
| `start` | Thức dậy, vươn vai | Khi vừa nạp xong level mới |

### 5.3. Bảng Ánh xạ Slot & Xương cho Skin mới (Ví dụ: Husky / Dog)
Dựa trên bộ khung xương `skeleton_1.json` và atlas `skeleton.png`, skin chó/mèo sử dụng các slot sau:
- **Đầu (`head`)**: Bounding box `312 × 296 px` (gắn xương `head_1` / `head_5`).
- **Tai trước (`f_ear`) & Tai sau (`b_ear`)**: Bounding box `136 × 168 px` (dao động lắc lư theo hàm chuyển động).
- **Mõm & Hàm (`mouth` / `mouth_eat`)**: Bounding box `176 × 136 px` (kéo giãn khi mở mồm).
- **Mũi (`nose`)**: Bounding box `72 × 56 px` (dành cho skin chó/husky).
- **Mắt (`L_eye`, `R_eye`) & Mí mắt**: Bounding box `88 × 88 px` (chớp mí trên/dưới và đảo đồng tử `pupil`).
- **Má (`cheek`)**: Bounding box `80 × 64 px` (phồng to khi nhai).

### 5.4. Quy trình Nghệ sĩ (Artist Workflow) Tạo Skin mới trong 3 Bước:
1. **Bước 1 (Vẽ Đầu trên Figma)**: Vẽ các bộ phận đầu (mặt, 2 tai, 2 mắt, mõm) theo đúng kích thước bounding box chuẩn của `skin_dog` hoặc `skin_cat`.
2. **Bước 2 (Vẽ Thân & Đuôi)**: Vẽ 3 hình phẳng $256 \times 256\text{ px}$:
   - `Snake_[Theme]_Body.png`: Thân thẳng hở 2 đầu trái phải.
   - `Snake_[Theme]_Corner.png`: Thân cua bo tròn góc $90^\circ$.
   - `Snake_[Theme]_Tail.png`: Đuôi bo nhọn tròn về phía sau.
3. **Bước 3 (Gán vào Unity)**: Tạo 1 `SnakeSpriteSkin` ScriptableObject:
   - Điền `spineSkinName = "skin_dog"` (hoặc tên skin mới).
   - Kéo 3 ảnh thân vào Inspector.
   - Hoàn tất! Skin mới hoạt động ngay lập tức với đầy đủ 12 animation VIP.

---

## 6. Hiển thị Teleporter (Cổng dịch chuyển)

Hiển thị cổng bám theo V1 (đối chiếu từ `SampleScene.unity` của bản export V1). Logic nằm ở `PuzzleRules`, phần hiển thị nằm ở `GameplayScreenController.PaintTeleport` và `Presentation/Snake/PortalFade.cs`.

### 6.1. Các ô liên quan
- **Ô cổng**: ô chứa ký tự `cdefCDEF`.
- **Ô hút**: phần có vệt sáng, nằm ở phía mở của cổng, là nơi rắn đi tới. Rắn đi qua ô này và bị hút vào cổng.
- **Túi (pocket)**: ô tường nằm ở phía ngược lại với ô hút. Đầu rắn đi vào túi thì bị ẩn, lệnh kế tiếp nhảy sang cổng cặp.
- **Mặt phẳng cổng**: nằm lệch `0.25` ô từ tâm ô cổng về phía túi. Đây là chỗ đĩa cổng nằm và là chỗ rắn mờ hẳn.

### 6.2. Hướng của cổng
Ký tự của ô cổng cho biết túi nằm ở phía nào (`Domain/Board/TeleportLayout.cs`). Phía mở, nơi có vệt sáng, là phía đối diện. Chữ hoa là nhóm thứ hai, cùng cách bố trí.

| Ký tự | Túi | Phía mở | Cổng vẽ |
| :--- | :--- | :--- | :--- |
| `c` / `C` | trên | dưới | nằm ngang, dính trần |
| `d` / `D` | dưới | trên | nằm ngang, trên sàn |
| `e` / `E` | trái | phải | dựng dọc |
| `f` / `F` | phải | trái | dựng dọc |

Bảng này khớp mọi cổng trong catalog (ô phía túi luôn là tường) và mọi lần dịch chuyển trong lời giải của 28 level có cổng.

### 6.3. Các lớp hình (từ dưới lên trên)
| Lớp | Sprite | Nằm ở |
| :--- | :--- | :--- |
| Vệt sáng phía sau | `teleport_light_{blue,orange,purple}_back` (V1: `tele_*_light_layer_2`) | `itemOverlay`, dưới đĩa cổng và dưới rắn |
| Đĩa cổng (core) | `teleport_core_*` | `itemOverlay`, dưới rắn |
| Rắn | | `snakeOverlay` |
| Viền cổng (rim) | `teleport_gate_*` | `portalFrontOverlay`, trên rắn |
| Vệt sáng phía trước | `teleport_light_*_front` (V1: `tele_*_light_layer_1`) | `portalFrontOverlay`, trên viền |

- **Màu và ký hiệu theo cặp**, hai đầu giống nhau: cặp chữ thường thứ nhất màu xanh dương + chấm tròn, cặp thứ hai màu xanh lá (sprite `*_orange`) + tam giác, cặp chữ hoa màu tím + hình thoi. Thứ tự cặp lấy từ `PuzzleRules.GetTeleportPairs`.
- Huy hiệu ký hiệu nằm trên tường phía túi (lệch `0.74` ô từ tâm ô cổng, cỡ `0.34` ô), nơi rắn không bao giờ được vẽ. Sprite sinh bằng code trong `Presentation/Items/TeleportFx.cs`.
- Vệt sáng có pivot ở mép phải (`0.5` theo trục dọc). Mép sáng ghim ngay sau mặt phẳng cổng (lệch `0.077` ô cho lớp sau, `0.181` ô cho lớp trước, về phía túi) và kéo dài về phía ô hút. Kích thước và offset lấy từ transform con của cổng V1 nhân với scale `0.959`.
- Art gốc có túi ở bên trái. Túi bên phải: đĩa và viền lật gương. Túi trên / dưới: xoay -90° / +90°. Vệt sáng lật gương ngược với đĩa và viền.
- `GameplayItemSkin` có 6 field `teleportLight{Blue,Orange,Purple}{Back,Front}`, gán trong `DefaultItemSkin.asset`.

### 6.4. Rắn đi vào / ra cổng
- Rắn **không biến mất đột ngột**. Trong ô hút, rắn mờ dần theo gradient: đậm hẳn ở mép vào của ô hút (cách mặt phẳng cổng `0.75` ô), trong suốt hoàn toàn đúng tại mặt phẳng cổng, bên kia mặt phẳng thì vô hình.
- Gradient là alpha theo từng đỉnh, tính ở `PortalFadeImage` (đốt thân và cổ, chia lưới 8×8 để mượt) và `PortalFadeSpine` (đầu Spine, qua `OnPostProcessVertices`, có xử lý PMA).
- Đốt nằm yên trong túi thì ẩn hẳn. Khi đang trượt vào hoặc ra khỏi túi, đốt vẫn được vẽ qua gradient.
- Sau khi vào cổng, đầu xuất hiện ở **cổng ra**, không phải bên cạnh cổng vào. Đầu trượt ra từ phía túi của cổng ra qua mặt phẳng của nó (`PortalMouthPosition`), nên sáng dần lên khi ló ra khỏi đĩa.

### 6.5. Phản hồi
| Tình huống | Hiệu ứng |
| :--- | :--- |
| Đầu đang chờ trong túi | Cổng cặp phát sáng nhịp thở; mũi tên mờ chỉ những hướng mà lệnh kế tiếp được chấp nhận (kể cả hướng dẫn tới chỗ chết) |
| Đầu đi qua, hoặc đá / bomb bị đẩy qua | Vòng sáng bung ra ở cả hai cổng (đẩy vật phát thêm âm `Teleport`) |
| Lệnh bị từ chối khi đầu trong túi, hoặc đẩy vật vào cổng mà đầu ra bị chặn | Cổng ra rung, nháy đỏ, vòng đỏ |

Bật Reduced Motion thì phát sáng và mũi tên đứng yên, không có vòng sáng và không rung (vẫn nháy đỏ).

### 6.6. Giới hạn đã biết
- Rắn đi ngang qua ô cổng theo hướng vuông góc (không vào túi) vẫn bị mờ một phần phía túi.
- Code V1 trong bản export chỉ còn hàm rỗng, nên bảng hướng ở 6.2 được suy ra từ dữ liệu level và lời giải, không phải từ source.
- Mesh Spine của đầu có ít đỉnh nên gradient ở đầu kém mịn hơn ở thân.

---

## 7. Hiển thị Cửa (Door)

Logic độ dài và hướng cửa nằm ở `Domain/Board/DoorLayout.cs` (cửa dài 2 ô). Phần vẽ nằm ở `GameplayScreenController.PaintDoor`.

### 7.1. Sprite
| Sprite | Vai trò |
| :--- | :--- |
| `door_bar_blue.png` / `door_bar_green.png` | Thanh chắn (V1: `thanh_ngang_*`), 344×116 px, 336 px/unit nên dày 0,345 ô. Đầu trái cắt phẳng (đầu gắn chốt), đầu phải bo tròn. Có `spriteBorder` (trái 24, phải 56 px) để kéo dài mà không méo đầu bo |
| `door_lock.png` | Chốt cửa màu xanh dương (V1: `chot_cua`), 136×184 px, mặt chốt hướng sang trái |
| `door_lock_green.png` | Chốt màu xanh lá, tạo bằng cách xoay hue của `door_lock.png` theo độ lệch giữa hai thanh chắn (V1 không có bản này) |

Màu theo ký tự: `l`, `m` xanh dương, `n`, `o` xanh lá (giả định, V1 không còn source để xác nhận).

### 7.2. Cách vẽ
- Chốt nằm ở phía tường của ô cửa, thanh kéo dài từ mép tường ra 2 ô, mặt chốt hướng về thanh. Chốt là một object riêng, xếp ngay **phía sau** thanh. Thanh **bắt đầu đúng mép chốt** (cách mép tường `0.14 + 0.405/2` ô) và chạy tới hết 2 ô của lối đi, nên thanh dài khoảng 1,66 ô và không đè lên chốt. Thanh được xoay/lật theo hướng của ký tự (`m`: treo xuống, `o`: sang phải, `l`: lên, `n`: sang trái).
- Cửa mở thì thanh biến mất, **chốt vẫn ở lại**. Hiệu ứng mở: thanh co ngắn lại về phía chốt trong 0,3 giây kèm chùm tia sáng, giống `DoChangeIE` của V1.
- Cửa đóng bị húc thì thanh rung và chớp đỏ. Nếu ô bị chặn là ô thứ hai của thanh thì rung đúng cánh cửa đó.

---

## 8. Hiển thị Laser

Logic nằm ở `PuzzleRules.TraceLasers` (hazard) và `PuzzleRules.GetLaserBeams` (cùng một tia, trả về cho view vẽ, kiểu `LaserBeamPath`). Phần vẽ nằm ở `GameplayScreenController.PaintLaserGun` / `RefreshLaserBeams` và `Presentation/Items/LaserBeamView.cs`.

### 8.1. Sprite
| Sprite | Vai trò |
| :--- | :--- |
| `laser_gun.png` | Súng, 130×214 px (214 px/unit). Mặc định quay sang **trái** (đầu phun màu vàng ở bên trái, vỏ sọc vàng đen bên phải) |
| `laser_beam_body.png` | **Thân tia** đỏ phát sáng với lõi trắng (V1: `laze_beam_new 1`), 749×191 px, pivot ở mép phải, sliced (viền trái 323, phải 182 px). Mới thêm vào V2 |
| `laser_beam.png` | Chỉ là quầng sáng đỏ nhỏ ở mép phải (V1: `laze_beam_new`, con của thanh chính), hiện chưa dùng |

### 8.2. Cách vẽ
- Ký tự `q` lên, `r` xuống, `s` phải, `t` trái. Súng quay theo hướng bắn (mặc định trái; `s` lật gương; `q` xoay -90°; `r` xoay +90°), thu nhỏ 0,8 và đặt sát tường của ô (lệch 0,439 ô so với tâm) giống V1.
- Tia bắt đầu ở đầu phun (lệch 0,2 ô so với tâm ô súng) và kéo dài tới chỗ nó dừng: mép ô cuối trước tường/khung cửa, cạnh viên đá/bomb, hoặc tâm ô có đốt rắn. Tia bị đá hoặc bomb đặt lên súng thì tắt.
- Thân tia dùng sprite sliced, cao đúng 1 ô, đầu bo giữ tỉ lệ gốc.
- Hiệu ứng: độ dày và độ sáng nhấp nháy nhẹ, ba xung sáng chạy dọc tia, đầu tia sáng lên cùng tia lửa văng ra khi chạm vật rắn. Khi tia dài ra hoặc ngắn lại (đẩy đá vào, mở cửa) nó trượt sang độ dài mới với 14 ô/giây thay vì nhảy tức thời.
- Bật Reduced Motion thì các hiệu ứng chuyển động tắt (tia đứng yên, không xung sáng, không tia lửa).

---

## 9. Hiển thị Mạng nhện (Spider net)

Ký tự `A`, sprite `Mechanics/spider_net.png` (184×184 px, trắng trong suốt viền đen), vẽ ở lớp vật phẩm, dưới rắn.
- Luôn **đung đưa nhẹ** (xoay ±1,8°, phồng xẹp 1,5%) bằng `SpiderWebSway`. Góc và scale tính từ thời gian nên không giật khi bàn cờ vẽ lại.
- Khi rắn, đá hoặc bomb **mới đáp vào** ô nhện ở cuối lượt, mạng rung như tấm bạt (co giãn ±16% tắt dần trong 0,8 giây), kèm một vòng sóng trắng lan ra và vài hạt bụi trắng.
- Nhện bị nổ phá thì mất ở lần vẽ lại, bụi nổ đã bắn ra từ hiệu ứng nổ.
- Bật Reduced Motion thì nhện đứng yên, không rung, không vòng sóng.

---

## 10. Hiển thị Thanh trượt (Slide bar)

Logic: `SlidePlatformState` (hai điểm dừng, ngang hay dọc, đang ở điểm nào) và `PuzzleRules.TogglePlatforms`. Phần vẽ: `GameplayScreenController.PaintSlidePlatforms` và `PlaySlidePlatformMotionRoutine`.

- Thanh là một tấm đặc chiếm **2 ô**: ô neo (`Current`) và ô liền trước theo trục của nó (bên trái nếu nằm ngang, bên dưới nếu dọc). Sprite `Mechanics/slide_platform.png` (802×234 px, có cục nút đỏ ở giữa) kéo ngang đủ 2 ô, dày `234/802` chiều dài. Thanh ngang có mặt trên ngang mặt trên của hai ô để rắn đứng lên; thanh dọc xoay -90°.
- Một **đường ray** tối màu được vẽ dọc đường thanh di chuyển giữa hai điểm dừng, dưới mọi vật khác.
- Khi nút `QRST` được nhấn (cạnh Released -> Pressed), thanh **trượt mượt** sang điểm dừng kia trong 0,38 giây (ease in-out), kèm âm `Move`. Đá và bomb nằm trên thanh trượt cùng nó. Thanh không di chuyển nếu ô đích bị chặn (tường, vật khác, rắn).
- Thanh trượt chặn tia laser ở vị trí hiện tại và là chỗ đỡ cho vật rơi.

---

## 11. Hiển thị Axit độc (Toxic)

Ký tự `6` (chỉ có trong các level Hard, ví dụ `hard-005`; `z` là đá đặt sẵn trên axit). Chết khi bất kỳ đốt nào chạm ô axit. Phần vẽ: `GameplayScreenController.RefreshToxicPools` và `Presentation/Items/ToxicPoolView.cs`.

- Sprite `Mechanics/toxic_acid.png` (1024×345 px) là một khối chất nhầy xanh có mặt trên gợn sóng. Một dãy ô axit liền nhau theo hàng ngang được vẽ thành **một hồ duy nhất** kéo rộng hết dãy (khớp V1 là hồ rộng 2 hoặc 3 ô), không vẽ từng ô một.
- Hồ luôn chuyển động: một bản sao lật gương trôi qua lại trên bản gốc làm mặt hồ gợn sóng, quầng sáng xanh nhịp thở phía sau, và các **bong bóng** nổi lên rồi vỡ (3 bong bóng mỗi ô).
- Hồ vẽ độc lập với ô nên đá nằm trên axit (`z`) vẫn vẽ đè lên hồ.
- Rắn chết vì axit thì có vệt nước bắn xanh và vòng sóng quanh đầu.
- Bật Reduced Motion thì chỉ còn khối tĩnh.

---

## 12. Hiển thị Cổng thoát (Exit portal)

Ký tự `X`, mỗi level có đúng một cổng. Mở khi hết táo thường (Challenge mở từ đầu). Phần vẽ: `GameplayScreenController.PaintExitFx`, `SwallowSnakeRoutine` và `Presentation/Items/ExitPortalFx.cs`.

- Sprite: `Environment/exit_portal.png` (đĩa xoáy tối, 528×528 px) vẽ trên bàn cờ, `exit_portal_rays.png` (chùm tia sáng mềm 512×512) vẽ ngay phía sau đĩa. Khung quả cam `exit_portal_frame.png` hiện chỉ dùng ở icon HUD (`ExitStatusView`), chưa vẽ trên bàn cờ. `exit_portal_mask.png` chưa dùng.
- Đĩa luôn xoay: khóa thì xám tối và gần như đứng yên (7°/giây), mở thì sáng, xoay 38°/giây và nhịp thở nhẹ. Khi mở có thêm chùm tia sáng ấm xoay ngược chiều, nhấp nháy phía sau.
- **Mở cổng:** khi ăn quả táo cuối, cổng nháy sáng trong 0,7 giây (tia sáng lóe lên, đĩa phồng ra) kèm âm `Unlock`.
- **Đường chặn của V1:** theo scene V1, `WinPortal` có 4 `SpriteMask` (`MaskTop/Bot/Left/Right`, cùng sprite `MaskPortal` 884×512 px, pivot ở mép trái, scale 0,2993) đặt đúng tâm đĩa; chỉ mask ứng với hướng rắn đi vào được bật (`AppleWorm_Portal.TurnOnMask`). Mép mask nằm cách tâm đĩa **0,45 ô** (150 px ở 100 px/unit), hơi cong. Các đốt rắn (sorting order 50, trên đĩa 41) dùng `VisibleOutsideMask` nên chỉ hiện ở ngoài mask.
- **Cách V2 làm đường chặn** (`ApplyExitClip`, `ExitCutOffset`): một đường **thẳng** vuông góc hướng rắn đi vào, đặt cách tâm đĩa **0,3 ô** (≈ 8/10 ô exit tính từ mép vào; V1 là 0,45). Phần thân nằm sau đường đó bị cắt đi, đốt nào bị che hết thì tắt. Vì `RectMask2D` bỏ qua chính object chứa nó (chỉ cắt object con), nên có hai đường cắt:
  - `Image` của chính đốt thân: cắt hình học trên mesh trong `PortalFadeImage` (`SetClip`, thuật toán Sutherland-Hodgman, mép sắc, nội suy vị trí và uv).
  - Đầu Spine và cổ rắn (là object con): `RectMask2D` thêm vào đốt, padding theo hướng rắn đi.
  Chưa làm được phần mép cong hình chữ D như V1.
- **Thứ tự lớp:** rắn vẽ **trước** (đè lên) vòng xoáy của cổng thoát, rồi bị cắt dần ở đường chặn. (Từng thử nhấc đĩa lên trên rắn nhưng trông rắn bị vòng đè lên, nên đã bỏ.)
- **Thắng:** thay vì thắng ngay khi đầu chạm cổng, **toàn bộ thân rắn bị hút vào cổng** (`SwallowSnakeRoutine`): đầu trượt tiếp theo hướng cũ qua tâm cổng, cả thân đi theo đường cũ của rắn (nhanh dần, 0,45-1,2 giây tùy độ dài rắn), đĩa quay nhanh và phát âm `Teleport`. Đường chặn cắt rắn dần, sau đó hiện bảng thắng. Rắn không hiện lại khi bàn cờ được vẽ lại.
- Lưu ý khi sửa: `exit_portal_rays.png.meta` phải để `textureType: 8` (Sprite), nếu để Default thì tia sáng không bao giờ hiện.
- Reduced Motion: đĩa và tia sáng đứng yên.

## 13. Popup thua (Lose popup)

Dựng trong `UiSceneGenerator.CreateLosePopup`, scene `Gameplay.unity`. Tên object là hợp đồng với `GameplayScreenController` (`LoseOverlay`, `LoseUndoButton`, `LoseRestartButton`, `LoseHomeButton`), nên khi đổi ảnh không đổi tên.

- Chữ đã in sẵn trong ảnh, nên component `Text` của tiêu đề và các nút bị tắt (controller vẫn có thể ghi vào, không hiện).
- Ảnh (đặt tên `btn_<popup>_<tên>_v2` giống nhóm `btn_win_*_v2`), kích thước là cả canvas PNG, có viền trong suốt:

| Object | Ảnh | Kích thước | Vị trí |
|---|---|---|---|
| `ModalRibbon` (biển TRY AGAIN, không phải nút) | `Buttons/btn_lose_tryagain_v2.png` | 760×428 | (0, 340) |
| `LoseUndoButton` | `Buttons/btn_lose_undo_v2.png` | 540×405 | (0, -20) |
| `LoseRestartButton` | `Buttons/btn_lose_restart_v2.png` | 401×226 | (-180, -250) |
| `LoseHomeButton` | `Buttons/btn_lose_home_v2.png` | 401×226 | (180, -250) |

## 14. Nút điều hướng (D-pad)

`UiSceneGenerator.CreateDpad`: 4 nút ảnh `Buttons/btn_dpad_{up,left,right,down}_v2.png` (1254×1254, mũi tên in sẵn, canvas 200×200). Xếp **3 hàng** hình chữ thập: lên ở giữa (0, -480), trái và phải (±150, -628), xuống ở giữa (0, -776). Tên object vẫn là `MoveUpButton/MoveLeftButton/MoveRightButton/MoveDownButton`.

## 15. Màn Credits

`Presentation/Screens/SettingsCreditsPanel.cs`, tạo lúc chạy từ `SettingsScreenController` (không sửa scene). Nút **CREDITS** nằm dưới thẻ cài đặt ở màn Settings, mở popup có tên game, ghi công nhạc (Kevin MacLeod, incompetech.com, CC BY 4.0: *Boogie Party*, *Casa Bossa Nova*, *Aerosol of my Love*) và nút đóng. Phím Escape đóng popup trước, rồi mới thoát màn Settings. Nếu đổi nhạc thì sửa `CreditsText` và `Content/Audio/Music/MUSIC_CREDITS.md`.
