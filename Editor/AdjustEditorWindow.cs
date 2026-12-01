using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Unity.Core.Helpers;

namespace Unity.Adjust.Editor
{
    /// <summary>
    /// Cửa sổ cấu hình Adjust trong Unity Editor:
    /// - Quản lý AppToken và Môi trường (Production / Sandbox)
    /// - Soạn thảo và xuất file cấu hình Assets/Resources/Info.json
    /// </summary>
    public class AdjustEditorWindow : EditorWindow
    {
        private string _appToken = "";
        private bool _isProduction = true;
        private string _targetExportPath = "Assets/Resources/Info.json";
        private Vector2 _scrollPos;

        [MenuItem("Unity Core/Adjust/Setup & Configuration", false, 18)]
        public static void ShowWindow()
        {
            var window = GetWindow<AdjustEditorWindow>("Adjust Setup");
            window.minSize = new Vector2(480, 400);
            window.Show();
        }

        // Cùng thứ tự với lúc chạy trên Android và với cửa sổ Setup của AppLovin.
        private static readonly string[] ConfigFiles =
        {
            "Assets/Resources/Info_Android.json",
            "Assets/Resources/Info.json",
            "Assets/Resources/Info_iOS.json",
        };

        private void OnEnable()
        {
            // Mở đúng file mà game đang dùng.
            foreach (var f in ConfigFiles)
            {
                if (File.Exists(FullPath(f))) { _targetExportPath = f; break; }
            }
            LoadCurrentSettings();
        }

        private void LoadCurrentSettings()
        {
            _appToken = "";
            _isProduction = true;
            try
            {
                string fullPath = FullPath(_targetExportPath);
                if (File.Exists(fullPath))
                {
                    string json = File.ReadAllText(fullPath);
                    _appToken = ExtractValue(json, "AdjustToken", "AdjustAppToken", "AppToken");
                    string env = ExtractValue(json, "AdjustEnvironment", "Environment");
                    if (!string.IsNullOrEmpty(env) && env.Equals("Sandbox", StringComparison.OrdinalIgnoreCase))
                    {
                        _isProduction = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdjustEditorWindow] Lỗi đọc cấu hình: {ex.Message}");
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            GUILayout.Label("Unity Adjust - Configuration", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Cấu hình App Token và Môi trường phân tích Attribution & Ad Revenue từ Adjust.", MessageType.Info);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("1. Cấu Hình Tài Khoản Adjust", EditorStyles.boldLabel);

            _appToken = EditorGUILayout.TextField("Adjust App Token:", _appToken);
            _isProduction = EditorGUILayout.Toggle("Production Environment:", _isProduction);
            if (!_isProduction)
            {
                EditorGUILayout.HelpBox("Đang ở chế độ Sandbox (dành cho môi trường Test & Debug).", MessageType.Warning);
            }

            EditorGUILayout.Space(4);
            _targetExportPath = EditorGUILayout.TextField("Export File:", _targetExportPath);

            EditorGUILayout.BeginHorizontal();
            foreach (var f in ConfigFiles)
            {
                if (GUILayout.Button(Path.GetFileName(f)))
                {
                    _targetExportPath = f;
                    LoadCurrentSettings();
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            if (GUILayout.Button("💾 Lưu Cấu Hình Vào Resources", GUILayout.Height(36)))
            {
                SaveConfigToResources();
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndScrollView();
        }

        private void SaveConfigToResources()
        {
            try
            {
                string fullPath = FullPath(_targetExportPath);
                string dir = Path.GetDirectoryName(fullPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string existing = File.Exists(fullPath) ? File.ReadAllText(fullPath) : "{\n}\n";
                string updated = FlatJson.Set(existing, "AdjustToken", _appToken ?? "", "AdjustAppToken");
                updated = FlatJson.Set(updated, "AdjustEnvironment", _isProduction ? "Production" : "Sandbox");

                File.WriteAllText(fullPath, updated, new UTF8Encoding(false));
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Thành công", $"Đã lưu cấu hình Adjust vào: {_targetExportPath}", "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog("Lỗi", $"Lỗi ghi file cấu hình: {ex.Message}", "OK");
            }
        }

        // Chỉ đọc / ghi khoá cấp ngoài cùng của Info*.json và giữ nguyên phần còn lại của file (FlatJson của core).
        // Bản trước tự chèn chuỗi vào file: thêm khoá mới thì thiếu dấu phẩy phía trước và thừa dấu phẩy phía sau,
        // file thành JSON không hợp lệ; token có dấu " cũng làm hỏng file.
        private static string ExtractValue(string json, params string[] keys) => AdjustConfigData.GetTopLevel(json, keys);

        private static string FullPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
    }
}
