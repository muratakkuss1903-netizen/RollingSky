#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RollingSky.EditorTools
{
    /// <summary>
    /// Editör her açıldığında (domain reload) şunları garanti eder:
    /// 1) RollingSkyMain sahnesi Build Settings'te İLK sahne olarak bulunur (APK boş SampleScene ile açılmasın).
    /// 2) Çalışma anında Shader.Find ile kullanılan shaderlar build'e her zaman dahil edilir (stripping koruması).
    /// Değişiklik yoksa hiçbir şeye dokunmaz.
    /// </summary>
    [InitializeOnLoad]
    public static class RollingSkyBuildFixer
    {
        const string ScenePath = "Assets/RollingSky/Scenes/RollingSkyMain.unity";

        static RollingSkyBuildFixer()
        {
            EditorApplication.delayCall += Fix;
        }

        static void Fix()
        {
            try
            {
                bool changed = false;

                string absolute = Path.Combine(Application.dataPath, "RollingSky/Scenes/RollingSkyMain.unity");
                if (File.Exists(absolute))
                {
                    var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                    bool isFirst = scenes.Count > 0 && scenes[0].path == ScenePath && scenes[0].enabled;
                    if (!isFirst)
                    {
                        scenes.RemoveAll(s => s.path == ScenePath);
                        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                        EditorBuildSettings.scenes = scenes.ToArray();
                        changed = true;
                    }
                }

                changed |= EnsureShaderIncluded("Universal Render Pipeline/Lit");
                changed |= EnsureShaderIncluded("Skybox/Procedural");

                if (changed)
                {
                    AssetDatabase.SaveAssets();
                    Debug.LogWarning("[RollingSky] Build ayarları güncellendi: RollingSkyMain ilk sahne yapıldı ve gerekli shaderlar build'e dahil edildi. APK'yı yeniden derleyin.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[RollingSky] BuildFixer hatası: " + e.Message);
            }
        }

        static bool EnsureShaderIncluded(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) return false;
            var asset = AssetDatabase.LoadMainAssetAtPath("ProjectSettings/GraphicsSettings.asset");
            if (asset == null) return false;
            var so = new SerializedObject(asset);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null || !prop.isArray) return false;
            for (int i = 0; i < prop.arraySize; i++)
            {
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == shader)
                    return false;
            }
            int idx = prop.arraySize;
            prop.InsertArrayElementAtIndex(idx);
            prop.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            return true;
        }
    }
}
#endif
