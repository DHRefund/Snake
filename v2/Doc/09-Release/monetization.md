# Kiếm tiền: quảng cáo, mua trong app, đo lường

## Trong game

| Chỗ | Quy tắc | Code |
|---|---|---|
| Banner | Chỉ ở gameplay, tải sẵn từ Boot | `BannerService`, `GameplayBanner` |
| Quảng cáo thưởng lấy xu | Popup Win và Shop, +50, không giới hạn số lượt | `RewardLedger` |
| Hint | 3 lượt miễn phí, sau đó xem quảng cáo hoặc 30 xu | `HintWallet`, `HintOfferPopup` |
| Bỏ qua màn | Sau 2 lần thua hoặc 3 lần chơi lại, xem quảng cáo. Không áp dụng cho màn cuối mỗi chế độ | `SkipOffer` |
| Interstitial | Khi rời popup Win (Next, Levels, Home); Normal từ màn 6; cách 3 lần thắng, 120 giây; im 180 giây sau quảng cáo thưởng | `InterstitialPacing` |
| No Ads (IAP) | Tắt banner và interstitial, giữ quảng cáo thưởng | `RemoveAdsStore` |

## Việc cần làm bên ngoài code

1. **AdMob**: ad unit **Interstitial** cho Android đã tạo và điền vào `AdUnitIds.cs`.
2. **AdMob > Privacy & messaging**: tạo message GDPR và US states. Analytics dựa vào câu trả lời này để biết khi nào
   không được thu thập.
3. **Unity Cloud**: Project Settings > Services, liên kết project. Chưa liên kết thì không gửi analytics.
4. **Unity Dashboard > Analytics > Event Manager**: khai báo các event và tham số bên dưới (event chưa khai báo bị loại).
5. **Play Console > Monetize > In-app products**: tạo sản phẩm một lần, id `remove_ads`, đặt giá, kích hoạt.
   Cần upload một bản AAB có gói Billing trước. Thử mua bằng tài khoản license tester.

## Event analytics

| Event | Tham số (kiểu) |
|---|---|
| `level_start`, `level_restart`, `level_skip`, `ad_interstitial` | `levelMode` (string), `levelNumber` (int) |
| `level_win` | `levelMode`, `levelNumber`, `moves` (int) |
| `level_lose` | `levelMode`, `levelNumber`, `reason` (string) |
| `hint_used` | `levelMode`, `levelNumber`, `source` (string: free, ad, coins) |
| `ad_rewarded` | `placement` (string: coins, hint, skip) |
| `remove_ads_granted` | không có |
