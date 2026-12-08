using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Antigravity.Editor
{
    /// <summary>
    /// Đăng ký 2 shader runtime (Aurelia/UI/ArenaBackdrop và Aurelia/UI/GoldSheen)
    /// vào ProjectSettings/GraphicsSettings.asset (m_AlwaysIncludedShaders) để không bị strip khi build Android APK.
    /// </summary>
    public static class ShaderGraphicsSettingsTool
    {
        private struct ShaderEntry
        {
            public string ShaderName;
            public string AssetPath;
        }

        private static readonly ShaderEntry[] RequiredShaders =
        {
            new ShaderEntry
            {
                ShaderName = "Aurelia/UI/ArenaBackdrop",
                AssetPath = "Assets/Shaders/AureliaArenaBackdrop.shader"
            },
            new ShaderEntry
            {
                ShaderName = "Aurelia/UI/GoldSheen",
                AssetPath = "Assets/Shaders/AureliaUISheen.shader"
            }
        };

        [MenuItem("Tools/Antigravity/⚙️ Đăng ký Shader vào GraphicsSettings (Android)")]
        public static void RegisterAureliaShadersInGraphicsSettings()
        {
            Object graphicsSettingsObj = GraphicsSettings.GetGraphicsSettings();
            if (graphicsSettingsObj == null)
            {
                Debug.LogError("[ShaderGraphicsSettingsTool] Không tìm thấy GraphicsSettings asset!");
                return;
            }

            SerializedObject serializedSettings = new SerializedObject(graphicsSettingsObj);
            SerializedProperty alwaysIncluded = serializedSettings.FindProperty("m_AlwaysIncludedShaders");
            if (alwaysIncluded == null || !alwaysIncluded.isArray)
            {
                Debug.LogError("[ShaderGraphicsSettingsTool] Không tìm thấy thuộc tính m_AlwaysIncludedShaders!");
                return;
            }

            List<string> added = new List<string>();
            List<string> alreadyPresent = new List<string>();
            List<string> missing = new List<string>();

            for (int i = 0; i < RequiredShaders.Length; i++)
            {
                ShaderEntry entry = RequiredShaders[i];
                Shader shader = Shader.Find(entry.ShaderName);
                if (shader == null)
                {
                    shader = AssetDatabase.LoadAssetAtPath<Shader>(entry.AssetPath);
                }

                if (shader == null)
                {
                    missing.Add($"{entry.ShaderName} ({entry.AssetPath})");
                    continue;
                }

                if (ContainsShader(alwaysIncluded, shader))
                {
                    alreadyPresent.Add(entry.ShaderName);
                    continue;
                }

                int insertIndex = alwaysIncluded.arraySize;
                alwaysIncluded.InsertArrayElementAtIndex(insertIndex);
                SerializedProperty element = alwaysIncluded.GetArrayElementAtIndex(insertIndex);
                element.objectReferenceValue = shader;
                added.Add(entry.ShaderName);
            }

            if (added.Count > 0)
            {
                serializedSettings.ApplyModifiedProperties();
                EditorUtility.SetDirty(graphicsSettingsObj);
                AssetDatabase.SaveAssets();
            }

            string summary =
                $"Đã thêm mới ({added.Count}): {(added.Count > 0 ? string.Join(", ", added) : "Không")}\n" +
                $"Đã có sẵn ({alreadyPresent.Count}): {(alreadyPresent.Count > 0 ? string.Join(", ", alreadyPresent) : "Không")}\n" +
                $"Không tìm thấy ({missing.Count}): {(missing.Count > 0 ? string.Join(", ", missing) : "Không")}";

            Debug.Log("[ShaderGraphicsSettingsTool]\n" + summary);
            EditorUtility.DisplayDialog("Đăng ký Shader (Android Build)", summary, "OK");
        }

        private static bool ContainsShader(SerializedProperty arrayProp, Shader target)
        {
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                SerializedProperty elem = arrayProp.GetArrayElementAtIndex(i);
                if (elem != null && elem.objectReferenceValue == target)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
