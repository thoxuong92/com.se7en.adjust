# Unity Adjust Service (UPM Package)

Package module tích hợp giải pháp phân bổ cài đặt người dùng (**Attribution Tracking**), sự kiện trong ứng dụng (**In-App Events**), liên kết sâu (**Deep Linking**), SKAdNetwork và theo dõi doanh thu quảng cáo (**Impression-Level Ad Revenue**) từ **Adjust** cho **Unity Core Framework**.

Được tích hợp sẵn với kiến trúc **Pluggable Service Bridge** (`Unity.Core`), tự động bắt doanh thu quảng cáo từ `Unity.Core.Services.Ads` (AppLovin MAX / AdMob) và bắn sang Adjust.

---

## 🚀 Các Tính Năng Nổi Bật

1. **Attribution, Deep Linking & SKAdNetwork**:
   - Tự động tích hợp với `Unity.Core.Services.Tracking.TrackingService` (doanh thu quảng cáo, event có token). Chỉ đăng ký vào `AnalyticsService` khi game khai báo bảng `AdjustEvents` (xem mục Hướng Dẫn Sử Dụng Code).
   - Tự động xử lý Cold Start & Runtime Deep Links (`Adjust.ProcessDeeplink`).
   - Tích hợp sẵn SKAdNetwork, Apple AdServices và IDFA Reading.

2. **Impression-Level Ad Revenue (ILR) Tracking**:
   - Tự động bắt `AdRevenueInfo` từ `TrackingService` và bắn `Adjust.TrackAdRevenue()` với nguồn `applovin_max_sdk` hoặc `admob_sdk`.

3. **Unity Editor Setup Tool**:
   - Menu: **`Unity Core > Adjust > Setup & Configuration`**.
   - Quản lý và lưu `AdjustToken`, `AdjustEnvironment` (Production / Sandbox) vào `Assets/Resources/Info_Android.json` (hoặc `Info.json`, `Info_iOS.json`: cửa sổ mở đúng file game đang dùng). Chỉ sửa hai khoá cấp ngoài cùng này, giữ nguyên phần còn lại của file. Bản 1.0.4 trở về trước có thể ghi ra JSON không hợp lệ khi thêm khoá mới: dùng từ 1.1.0.

4. **Không bị loại khi build (managed stripping)**:
   - Assembly `Unity.Adjust` được đánh dấu `[assembly: AlwaysLinkAssembly]`, nên provider vẫn tự đăng ký trên thiết bị dù không code nào của game tham chiếu tới nó (từ bản 1.0.4; các bản trước bị Unity loại khỏi bản build).
   - File `link.xml` trong package không được Unity dùng. Nếu build với Managed Stripping Level = High mà thiếu symbol của Adjust SDK, chép nội dung file đó vào một `link.xml` trong `Assets/`.

---

## 📦 Cài Đặt Vào Dự Án

Package được phát hành lên registry UPM riêng của SE7EN: `https://upm.se7engames.com` (cần đăng nhập). Cách đăng nhập registry (`npm login` + `.upmconfig.toml`) xem ở README của [com.se7en.core](https://github.com/thoxuong92/com.se7en.core).

### Cách 1: Qua Package Manager Hub (Khuyên Dùng)
Cài `com.se7en.core` trước, mở **`Unity Core > Package Manager Hub`** rồi bấm **Install** ở module này. Hub tự thêm scoped registry và cài bản mới nhất.

### Cách 2: Qua file `Packages/manifest.json`
```json
{
  "scopedRegistries": [
    {
      "name": "SE7EN",
      "url": "https://upm.se7engames.com",
      "scopes": ["com.se7en"]
    }
  ],
  "dependencies": {
    "com.se7en.core": "1.1.0",
    "com.se7en.adjust": "1.1.0"
  }
}
```

### Cách 3: Qua Git URL (dự phòng, không cần đăng nhập registry)
```json
{
  "dependencies": {
    "com.se7en.core": "https://github.com/thoxuong92/com.se7en.core.git",
    "com.se7en.adjust": "https://github.com/thoxuong92/com.se7en.adjust.git"
  }
}
```

### Phát hành phiên bản mới
Tăng `version` trong `package.json`, ghi `CHANGELOG.md`, rồi push lên `main`. Workflow `Publish UPM` tự publish lên registry (cần secret `UPM_TOKEN`). Quy tắc `.meta`, thư mục `~` và xử lý sự cố: xem mục **Phát Hành Phiên Bản Mới** trong README của [com.se7en.core](https://github.com/thoxuong92/com.se7en.core).

---

## 🛠️ Hướng Dẫn Sử Dụng Code

Doanh thu quảng cáo tự được gửi sang Adjust, game không cần gọi gì.

### Event phải có token

Adjust chỉ nhận event có **event token** (6 ký tự, tạo trên dashboard Adjust). Khai báo bảng tên event → token trong `Info*.json`:

```json
{
  "AdjustToken": "…",
  "AdjustEnvironment": "Production",
  "AdjustEvents": {
    "level_complete": "abc123",
    "purchase": "xyz789"
  }
}
```

```csharp
using System.Collections.Generic;
using Unity.Core.Services.Analytics;
using Unity.Core.Services.Tracking;

// 1. Event của game: chỉ event có trong bảng AdjustEvents mới được gửi sang Adjust (kèm tham số dạng callback
//    parameter). Mọi event khác vẫn tới Firebase như thường và bị Adjust bỏ qua, không báo lỗi.
AnalyticsService.LogEvent("level_complete", new Dictionary<string, object>
{
    ["level"] = 10,
    ["score"] = 5000
});

// 2. Theo dõi chuyển đổi với doanh thu: truyền tên trong bảng AdjustEvents, hoặc chính event token.
TrackingService.TrackEvent("purchase", 4.99, "USD");
```

Bản 1.0.4 trở về trước lấy tên event làm token và gửi mọi event của game sang Adjust, nên Adjust từ chối và ghi lỗi cho từng event.

### Lúc nào Adjust SDK không chạy

`AdjustTrackingProvider.IsSdkStarted` là `false` trong Unity Editor (Adjust SDK không chạy ở Editor), khi `AdjustToken` rỗng hoặc khi khởi tạo lỗi. Khi đó mọi lệnh gửi sang Adjust bị bỏ qua và chỉ ghi log dạng `[AdjustTrackingProvider:Mock]`.

---

## 👨‍💻 Tác Giả & Bản Quyền
- **Tác giả**: **joukyuu**
- **Repository**: [thoxuong92/com.se7en.adjust](https://github.com/thoxuong92/com.se7en.adjust.git)
