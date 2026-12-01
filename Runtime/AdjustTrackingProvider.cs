using System;
using System.Collections.Generic;
using AdjustSdk;
using UnityEngine;
using Unity.Core.Logging;
using Unity.Core.Services.Ads;
using Unity.Core.Services.Analytics;
using Unity.Core.Services.Tracking;

namespace Unity.Adjust
{
    /// <summary>
    /// Adapter tích hợp Adjust Attribution, Deep Linking & Analytics với Unity Core Framework.
    /// Quản lý vòng đời SDK, gửi sự kiện In-App Events, và gửi Impression-Level Ad Revenue.
    ///
    /// Adjust chỉ nhận event có event token (tạo trên dashboard Adjust). Game khai báo bảng tên event → token trong
    /// Info*.json (khoá "AdjustEvents"); event không có trong bảng thì không gửi sang Adjust.
    /// </summary>
    public class AdjustTrackingProvider : ITrackingProvider, IAnalyticsProvider
    {
        public string ProviderName => "Adjust";
        public AdjustConfigData Config { get; private set; }

        private bool _isInitialized;

        /// <summary>Initialize() đã chạy (kể cả khi chạy Mock vì thiếu App Token hoặc đang ở Editor).</summary>
        public bool IsInitialized => _isInitialized;

        /// <summary>
        /// Adjust SDK đã được khởi tạo thật. false trong Unity Editor (Adjust SDK không chạy ở Editor), khi thiếu App
        /// Token hoặc khi khởi tạo lỗi: lúc đó mọi lệnh gửi sang Adjust bị bỏ qua.
        /// </summary>
        public bool IsSdkStarted { get; private set; }

        private bool _deeplinkHooked;
        private readonly HashSet<string> _warnedEvents = new HashSet<string>();

        private const string DiagnosticsSectionName = "Adjust";

        // Các giá trị Adjust SDK trả về bất đồng bộ, giữ lại để in trong báo cáo chẩn đoán.
        private string _sdkVersion = "(đang lấy)";
        private string _adid = "(đang lấy)";
        private string _googleAdId = "(đang lấy)";
        private string _attribution = "(đang lấy)";
        private string _notStartedReason = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoRegister()
        {
            var provider = new AdjustTrackingProvider();
            TrackingService.AddProvider(provider);

            // Chỉ nhận event của AnalyticsService khi game có khai báo event token: không có token nào thì Adjust
            // không nhận được event nào, đăng ký chỉ tốn công và làm nhiễu log.
            if (provider.Config != null && provider.Config.EventTokens.Count > 0)
            {
                AnalyticsService.AddProvider(provider);
            }
        }

        public void Initialize()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            AppLogger.Log("[AdjustTrackingProvider] Khởi tạo Adjust SDK...");
            Config = AdjustConfigData.LoadFromResources();
            DiagnosticsMode.RegisterSection(DiagnosticsSectionName, FillDiagnostics);

            if (string.IsNullOrEmpty(Config.AppToken))
            {
                _notStartedReason = "Info*.json không có App Token (khoá \"AdjustToken\")";
                AppLogger.LogWarning("[AdjustTrackingProvider] AppToken rỗng. Chạy ở chế độ Mock.");
                DiagnosticsMode.PrintSection(DiagnosticsSectionName);
                return;
            }

            if (Application.isEditor)
            {
                // Adjust SDK không chạy trong Editor và in lỗi ở mỗi lệnh gọi: không gọi nó ở đây.
                _notStartedReason = "Unity Editor (Adjust SDK không chạy ở Editor)";
                AppLogger.Log($"[AdjustTrackingProvider] Unity Editor: không khởi tạo Adjust SDK (có App Token, {Config.EventTokens.Count} event token). Chạy ở chế độ Mock.");
                DiagnosticsMode.PrintSection(DiagnosticsSectionName);
                return;
            }

            try
            {
#if UNITY_ANDROID && UNITY_2019_2_OR_NEWER
                if (!_deeplinkHooked)
                {
                    _deeplinkHooked = true;
                    Application.deepLinkActivated += OnDeepLinkActivated;
                }

                if (!string.IsNullOrEmpty(Application.absoluteURL))
                {
                    AdjustSdk.Adjust.ProcessDeeplink(new AdjustDeeplink(Application.absoluteURL));
                }
#endif

                var env = Config.IsProduction ? AdjustEnvironment.Production : AdjustEnvironment.Sandbox;
                var adjustConfig = new AdjustConfig(Config.AppToken, env, false)
                {
                    // Chế độ chẩn đoán bật log chi tiết của Adjust (tag "Adjust" trong logcat): thấy từng gói gửi đi
                    // và trả lời của máy chủ.
                    LogLevel = DiagnosticsMode.Enabled ? AdjustLogLevel.Verbose : AdjustLogLevel.Info,
                    IsSendingInBackgroundEnabled = false,
                    IsDeferredDeeplinkOpeningEnabled = Config.IsDeferredDeeplinkOpeningEnabled,
                    IsCoppaComplianceEnabled = false,
                    IsCostDataInAttributionEnabled = false,
                    IsPreinstallTrackingEnabled = false,
                    IsPlayStoreKidsComplianceEnabled = false,
                    IsAdServicesEnabled = Config.IsAdServicesEnabled,
                    IsIdfaReadingEnabled = Config.IsIdfaReadingEnabled,
                    IsLinkMeEnabled = false,
                    IsSkanAttributionEnabled = Config.IsSkanAttributionEnabled
                };

                AdjustSdk.Adjust.InitSdk(adjustConfig);
                IsSdkStarted = true;

                // Không in App Token ra log, kể cả một phần: log nằm trên máy người dùng.
                AppLogger.Log($"[AdjustTrackingProvider] Adjust SDK đã khởi tạo thành công (có App Token, môi trường {env}, {Config.EventTokens.Count} event token).");
                if (DiagnosticsMode.Enabled) RequestDiagnosticsValues();
            }
            catch (Exception ex)
            {
                _notStartedReason = "Adjust.InitSdk lỗi: " + ex.Message;
                AppLogger.LogError($"[AdjustTrackingProvider] Lỗi khởi tạo SDK: {ex.Message}");
                DiagnosticsMode.PrintSection(DiagnosticsSectionName);
            }
        }

        // Mục "Adjust" của báo cáo chẩn đoán. App Token chỉ in dạng che, và chỉ khi người test bật chế độ chẩn đoán.
        private void FillDiagnostics(DiagnosticsSection s)
        {
            s.Add("sdk_started", IsSdkStarted);
            if (!IsSdkStarted && !string.IsNullOrEmpty(_notStartedReason)) s.Add("not_started_reason", _notStartedReason);

            s.Add("app_token", DiagnosticsMode.Mask(Config.AppToken, 4, 2))
                .Add("environment", Config.IsProduction ? "Production" : "Sandbox")
                .Add("in_analytics_service", AnalyticsService.Contains(this) ? "có (gửi các event trong bảng AdjustEvents)" : "không (bảng AdjustEvents trống)")
                .Add("event_tokens", Config.EventTokens.Count);
            foreach (var kvp in Config.EventTokens) s.Add("event." + kvp.Key, kvp.Value);

            if (!IsSdkStarted) return;
            s.Add("sdk_version", _sdkVersion)
                .Add("adid", _adid)
                .Add("google_ad_id", _googleAdId)
                .Add("attribution", _attribution);
        }

        // Hỏi Adjust SDK các giá trị chỉ lấy được bất đồng bộ, rồi in mục "Adjust" mỗi khi có thêm giá trị.
        private void RequestDiagnosticsValues()
        {
            DiagnosticsMode.PrintSection(DiagnosticsSectionName);

            AdjustSdk.Adjust.GetSdkVersion(version =>
            {
                _sdkVersion = string.IsNullOrEmpty(version) ? "(không rõ)" : version;
                DiagnosticsMode.Log(DiagnosticsSectionName, "sdk_version = " + _sdkVersion);
            });
            AdjustSdk.Adjust.GetAdid(adid =>
            {
                _adid = string.IsNullOrEmpty(adid) ? "(chưa có: Adjust chưa đăng ký xong lượt cài đặt)" : adid;
                DiagnosticsMode.Log(DiagnosticsSectionName, "adid = " + _adid);
            });
            AdjustSdk.Adjust.GetGoogleAdId(googleAdId =>
            {
                _googleAdId = string.IsNullOrEmpty(googleAdId) ? "(không lấy được)" : googleAdId;
                DiagnosticsMode.Log(DiagnosticsSectionName, "google_ad_id = " + _googleAdId);
            });
            AdjustSdk.Adjust.GetAttribution(attribution =>
            {
                _attribution = attribution == null
                    ? "(chưa có)"
                    : $"network={attribution.Network} campaign={attribution.Campaign} adgroup={attribution.Adgroup} creative={attribution.Creative} tracker={attribution.TrackerName}";
                DiagnosticsMode.Log(DiagnosticsSectionName, "attribution = " + _attribution);
            });
        }

        public void Shutdown()
        {
            AppLogger.Log("[AdjustTrackingProvider] Đóng Adjust Adapter.");
            if (_deeplinkHooked)
            {
                _deeplinkHooked = false;
                Application.deepLinkActivated -= OnDeepLinkActivated;
            }
            _isInitialized = false;
            IsSdkStarted = false;
        }

        private void OnDeepLinkActivated(string deeplink)
        {
            if (IsSdkStarted) AdjustSdk.Adjust.ProcessDeeplink(new AdjustDeeplink(deeplink));
        }

        /// <summary>
        /// Event token của Adjust cho một tên event: tra bảng "AdjustEvents" trước; không có thì chấp nhận chính chuỗi
        /// đó nếu nó có dạng một event token (6 ký tự chữ thường / số). Trả về null khi không có token.
        /// </summary>
        public string ResolveEventToken(string eventNameOrToken)
        {
            if (string.IsNullOrEmpty(eventNameOrToken) || Config == null) return null;
            if (Config.EventTokens.TryGetValue(eventNameOrToken, out string token)) return token;
            return LooksLikeEventToken(eventNameOrToken) ? eventNameOrToken : null;
        }

        private static bool LooksLikeEventToken(string value)
        {
            if (value.Length != 6) return false;
            foreach (char c in value)
            {
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                if (!ok) return false;
            }
            return true;
        }

        #region ITrackingProvider
        public void TrackRevenue(AdRevenueInfo revenueInfo)
        {
            if (revenueInfo == null) return;

            if (!IsSdkStarted)
            {
                AppLogger.Log($"[AdjustTrackingProvider:Mock] TrackAdRevenue: {revenueInfo.Revenue} {revenueInfo.Currency} ({revenueInfo.Format})");
                return;
            }

            try
            {
                string source = "applovin_max_sdk";
                if (!string.IsNullOrEmpty(revenueInfo.Source) && revenueInfo.Source.IndexOf("AdMob", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    source = "admob_sdk";
                }

                var adRevenue = new AdjustAdRevenue(source);
                adRevenue.SetRevenue(revenueInfo.Revenue, string.IsNullOrEmpty(revenueInfo.Currency) ? "USD" : revenueInfo.Currency);
                adRevenue.AdRevenueNetwork = revenueInfo.NetworkName;
                adRevenue.AdRevenueUnit = revenueInfo.AdUnitId;
                adRevenue.AdRevenuePlacement = revenueInfo.Placement;

                AdjustSdk.Adjust.TrackAdRevenue(adRevenue);
                DiagnosticsMode.Log(DiagnosticsSectionName, $"gửi ad revenue (source={source}) {revenueInfo.Revenue.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture)} {revenueInfo.Currency}");
                AppLogger.Log($"[AdjustTrackingProvider] TrackAdRevenue: {revenueInfo.Revenue} {revenueInfo.Currency} ({revenueInfo.Format})");
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[AdjustTrackingProvider] Lỗi log Ad Revenue: {ex.Message}");
            }
        }

        /// <summary>
        /// Gửi một event sang Adjust. <paramref name="eventToken"/> là event token của Adjust, hoặc tên event có trong
        /// bảng "AdjustEvents" của Info*.json. Chuỗi không phải token và không có trong bảng thì bị bỏ qua (cảnh báo
        /// một lần cho mỗi tên).
        /// </summary>
        public void TrackEvent(string eventToken, double? revenue = null, string currency = null)
        {
            if (string.IsNullOrEmpty(eventToken)) return;

            string token = ResolveEventToken(eventToken);
            if (token == null)
            {
                DiagnosticsMode.Log(DiagnosticsSectionName, $"BỎ QUA TrackEvent '{eventToken}': không phải event token và không có trong bảng AdjustEvents");
                if (_warnedEvents.Count < 100 && _warnedEvents.Add(eventToken))
                {
                    AppLogger.LogWarning($"[AdjustTrackingProvider] Bỏ qua event '{eventToken}': không phải event token của Adjust và không có trong bảng \"{AdjustConfigData.EventsKey}\" của Info*.json.");
                }
                return;
            }

            if (!IsSdkStarted)
            {
                AppLogger.Log($"[AdjustTrackingProvider:Mock] TrackEvent: {eventToken}");
                return;
            }

            try
            {
                var adjustEvent = new AdjustEvent(token);
                if (revenue.HasValue)
                {
                    adjustEvent.SetRevenue(revenue.Value, string.IsNullOrEmpty(currency) ? "USD" : currency);
                }

                AdjustSdk.Adjust.TrackEvent(adjustEvent);
                AppLogger.Log($"[AdjustTrackingProvider] TrackEvent: {eventToken}");
                DiagnosticsMode.Log(DiagnosticsSectionName, $"gửi TrackEvent '{eventToken}' với token {token}");
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[AdjustTrackingProvider] Lỗi TrackEvent: {ex.Message}");
            }
        }
        #endregion

        #region IAnalyticsProvider
        /// <summary>
        /// Chỉ gửi sang Adjust các event có token trong bảng "AdjustEvents"; mọi event khác của game bị bỏ qua (Adjust
        /// từ chối event không có token và ghi lỗi cho từng cái).
        /// </summary>
        public void LogEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            if (string.IsNullOrEmpty(eventName) || !IsSdkStarted || Config == null) return;
            if (!Config.EventTokens.TryGetValue(eventName, out string token)) return;
            DiagnosticsMode.Log(DiagnosticsSectionName, $"gửi event '{eventName}' với token {token}");

            try
            {
                var adjustEvent = new AdjustEvent(token);
                if (parameters != null)
                {
                    foreach (var kvp in parameters)
                    {
                        if (kvp.Value != null)
                        {
                            adjustEvent.AddCallbackParameter(kvp.Key, kvp.Value.ToString());
                        }
                    }
                }

                AdjustSdk.Adjust.TrackEvent(adjustEvent);
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[AdjustTrackingProvider] Lỗi LogEvent: {ex.Message}");
            }
        }

        public void SetUserProperty(string propertyName, string propertyValue)
        {
            if (string.IsNullOrEmpty(propertyName) || !IsSdkStarted) return;
            AdjustSdk.Adjust.AddGlobalCallbackParameter(propertyName, propertyValue);
        }

        public void SetUserId(string userId)
        {
            if (string.IsNullOrEmpty(userId) || !IsSdkStarted) return;
            AdjustSdk.Adjust.AddGlobalPartnerParameter("user_id", userId);
        }
        #endregion
    }
}
