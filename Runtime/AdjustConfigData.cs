using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Core.Helpers;
using Unity.Core.Logging;

namespace Unity.Adjust
{
    [Serializable]
    public class AdjustConfigData
    {
        /// <summary>Khoá trong Info*.json chứa bảng tên event → event token của Adjust.</summary>
        public const string EventsKey = "AdjustEvents";

        public string AppToken = "";
        public bool IsProduction = true;
        public bool IsDeferredDeeplinkOpeningEnabled = true;
        public bool IsAdServicesEnabled = true;
        public bool IsIdfaReadingEnabled = true;
        public bool IsSkanAttributionEnabled = true;

        /// <summary>
        /// Bảng tên event của game → event token của Adjust (6 ký tự, tạo trên dashboard Adjust), lấy từ khoá
        /// "AdjustEvents" trong Info*.json, ví dụ <c>"AdjustEvents": { "level_complete": "abc123" }</c>.
        /// Adjust chỉ nhận event có token: event không có trong bảng này không được gửi sang Adjust.
        /// </summary>
        public Dictionary<string, string> EventTokens = new Dictionary<string, string>();

        public static AdjustConfigData LoadFromResources()
        {
            var config = new AdjustConfigData();
            try
            {
                string platformSuffix = Application.platform == RuntimePlatform.Android ? "_Android" : (Application.platform == RuntimePlatform.IPhonePlayer ? "_iOS" : "");
                TextAsset data = Resources.Load<TextAsset>($"Info{platformSuffix}") ?? Resources.Load<TextAsset>("Info");

                if (data != null && !string.IsNullOrEmpty(data.text))
                {
                    string text = data.text;
                    config.AppToken = GetTopLevel(text, "AdjustToken", "AdjustAppToken", "AppToken");
                    string env = GetTopLevel(text, "AdjustEnvironment", "Environment");
                    if (!string.IsNullOrEmpty(env) && env.Equals("Sandbox", StringComparison.OrdinalIgnoreCase))
                    {
                        config.IsProduction = false;
                    }

                    config.EventTokens = ParseEventTokens(GetTopLevelRaw(text, EventsKey));
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError($"[AdjustConfigData] Lỗi đọc cấu hình từ Resources: {ex.Message}");
            }
            return config;
        }

        /// <summary>
        /// Giá trị của khoá cấp ngoài cùng đầu tiên có trong <paramref name="keys"/>; "" nếu không có. Chỉ đọc cấp
        /// ngoài cùng, không lấy nhầm dữ liệu riêng của game lồng bên trong file. Ưu tiên đúng hoa thường, không có
        /// thì chấp nhận khác hoa thường (các bản trước không phân biệt).
        /// </summary>
        public static string GetTopLevel(string json, params string[] keys)
        {
            string exact = FlatJson.Get(json, keys);
            if (!string.IsNullOrEmpty(exact)) return exact;

            string raw = GetTopLevelRaw(json, keys).Trim();
            if (raw.Length == 0 || raw[0] == '{' || raw[0] == '[') return "";
            return raw;
        }

        // Như GetTopLevel nhưng trả về cả object / mảng lồng bên trong ở dạng nguyên văn JSON.
        private static string GetTopLevelRaw(string json, params string[] keys)
        {
            string exact = FlatJson.GetRaw(json, keys);
            if (!string.IsNullOrEmpty(exact)) return exact;

            Dictionary<string, string> all = FlatJson.Parse(json);
            foreach (var key in keys)
            {
                foreach (var kvp in all)
                {
                    if (string.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase)) return kvp.Value;
                }
            }
            return "";
        }

        private static Dictionary<string, string> ParseEventTokens(string rawJson)
        {
            var tokens = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(rawJson)) return tokens;

            foreach (var kvp in FlatJson.Parse(rawJson))
            {
                string name = kvp.Key.Trim();
                string token = (kvp.Value ?? "").Trim();
                if (name.Length > 0 && token.Length > 0) tokens[name] = token;
            }
            return tokens;
        }
    }
}
