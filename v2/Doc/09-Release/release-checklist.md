# Checklist phát hành Google Play — Snake & Apple (Lumora Studio)

Package: `com.lumora.snakeapple` · Version 1.0 · Version code bắt đầu từ 1

## A. Đã làm sẵn trong code

- [x] Build AAB cho Google Play: menu **Snake Apple V2 > Build > Android AAB (Google Play upload)**.
  Bản này bắt buộc phải có keystore, và tự tăng version code sau mỗi lần build thành công.
- [x] Release dùng mã quảng cáo AdMob thật, bản dev/test dùng quảng cáo test (`AdUnitIds.cs`).
- [x] Hỏi đồng ý quảng cáo (GDPR / các bang ở Mỹ) bằng Google UMP khi mở game (`AdsService.cs`).
      Trong Settings có nút **AD PRIVACY** để người chơi đổi lựa chọn (chỉ hiện khi Google yêu cầu).
- [x] Settings có nút **PRIVACY POLICY**, tự hiện khi điền `AppLinks.PrivacyPolicyUrl`.
- [x] Coin khởi đầu: 500. Skin mặc định: Classic.
- [x] Logo Lumora Studio, `companyName` = Lumora Studio.
- [x] IL2CPP, ARM64, Android 7.1+ (API 25), target API = mới nhất đã cài.
- [x] `.gitignore` chặn `*.keystore`, `*.jks`.

## B. Việc bạn cần làm

### 1. Keystore (bắt buộc, làm một lần)
1. Unity: **Project Settings > Player > Android > Publishing Settings > Keystore Manager > Create New**.
2. Lưu file keystore **ngoài thư mục project** (hoặc trong `v2/Keystore/`, thư mục này đã bị git bỏ qua).
3. **Sao lưu file keystore và mật khẩu ở 2 nơi** (ví dụ Google Drive và USB). Mất keystore thì không cập nhật được game.
4. Khi tạo app trên Play Console, bật **Play App Signing** (mặc định đã bật). Khi đó keystore của bạn chỉ là
   "upload key": nếu lỡ mất thì vẫn xin Google đổi được.
5. Unity quên mật khẩu sau mỗi lần khởi động lại: mỗi lần build hãy nhập lại trong Publishing Settings, hoặc đặt
   biến môi trường `SNAKE_KEYSTORE_PASS` và `SNAKE_KEY_ALIAS_PASS`.

### 2. Target API
Google Play yêu cầu target API mới (năm 2026 tối thiểu là **API 35**, kiểm tra lại mức hiện tại trên Play Console).
Trong Unity: **Edit > Preferences > External Tools**, hoặc Android SDK Manager, cài SDK mới nhất. Builder đặt target
"Auto" nên sẽ tự dùng bản cao nhất đã cài.

### 3. Website (privacy policy và app-ads.txt)
1. Ngày và email đã điền xong. Tải `privacy-policy.html` lên trang web studio (nếu sửa `privacy-policy.md` thì
   sửa cả file HTML).
2. Dán link vào `AppLinks.PrivacyPolicyUrl` (`Assets/Game/Runtime/Presentation/AppLinks.cs`) và vào Play Console.
3. Đặt file `app-ads.txt` ở **thư mục gốc domain website** của bạn (ví dụ `https://lumorastudio.com/app-ads.txt`),
   rồi khai báo website đó trong mục "Website" của Play Console store listing.

### 4. AdMob
1. AdMob > Apps: liên kết app với Google Play (`com.lumora.snakeapple`) sau khi app lên store.
2. AdMob > **Privacy & messaging**: tạo message **GDPR** (và **US state regulations** nếu muốn) cho app này.
   Nếu không tạo, form xin đồng ý sẽ không hiện và quảng cáo ở châu Âu sẽ rất ít.
3. Không bao giờ tự bấm quảng cáo thật. Muốn thử quảng cáo thì dùng bản dev/fast test (luôn dùng quảng cáo test).

### 5. Play Console
- **Data safety** (trả lời theo những gì AdMob thu thập):
  - Thu thập dữ liệu: **Có**. Chia sẻ: **Có** (với Google AdMob để quảng cáo).
  - Loại dữ liệu: **Device or other IDs** (advertising ID), **App activity > App interactions** (tương tác quảng cáo),
    **Approximate location** (từ IP), **App info and performance > Diagnostics**.
  - Mục đích: Advertising or marketing, Analytics, Fraud prevention / security.
  - Mã hoá khi truyền: **Có**. Người dùng có thể yêu cầu xoá: dữ liệu chỉ lưu trên máy, gỡ game là xoá.
- **Ads**: khai báo "App contains ads" = **Có**.
- **Target audience**: nên chọn **13+** (hoặc 13–15 trở lên). Nếu chọn cả dưới 13 tuổi, app phải tuân theo
  Families Policy (quảng cáo cho trẻ em, cấu hình AdMob riêng). Hãy báo mình nếu muốn hướng tới trẻ em.
- **Content rating**: làm bảng câu hỏi IARC (game giải đố, không bạo lực → thường ra mức Everyone / 3+).
- **Store listing**: icon 512×512, feature graphic 1024×500, tối thiểu 2 ảnh chụp màn hình điện thoại,
  mô tả ngắn (≤ 80 ký tự) và mô tả đầy đủ.
- **Testing**: tài khoản nhà phát triển cá nhân mới phải chạy **closed testing với ít nhất 12 người trong 14 ngày**
  trước khi được phát hành production.

### 6. Kiểm tra trước khi build
- [ ] Mở Unity, để Unity tạo lại scene (UI version 29), không có lỗi trong Console.
- [ ] Chạy thử: cưa xoay, đầu rắn thẳng hàng với thân, skin mặc định Classic, nút xem quảng cáo trong shop,
      logo Lumora, Settings (Credits, Privacy).
- [ ] Build **Android APK (fast test)**, cài lên máy thật, chơi vài màn, xem quảng cáo test.
- [ ] Commit git, rồi build **Android AAB (Google Play upload)** và upload lên Play Console.

## C. Kiếm tiền (xem `monetization.md`)

Làm các mục trong `monetization.md` trước khi build AAB. Data safety trên Play Console cần khai thêm:
**App activity** (sự kiện chơi game, Unity Analytics) và **Financial info > Purchase history** (mua trong app).
