using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RollingSky.EditorTools
{
    /// <summary>
    /// Rolling Sky ana sahnesini tek tıkla kurar:
    /// Üst menü → Rolling Sky → Sahneyi Kur
    /// Sahne yalnızca RollingSkyBootstrap taşır; dünya (kamera, ışık, pist, top, UI)
    /// çalışma anında kodla kurulur. Sahne Build Settings'e de eklenir.
    /// </summary>
    public static class RollingSkySceneBuilder
    {
        const string FolderPath = "Assets/RollingSky/Scenes";
        const string ScenePath = FolderPath + "/RollingSkyMain.unity";
        const string MenuRoot = "Rolling Sky/";

        [MenuItem(MenuRoot + "Sahneyi Kur")]
        public static void BuildScene()
        {
            EnsureFolder("Assets", "RollingSky");
            EnsureFolder("Assets/RollingSky", "Scenes");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("RollingSkyBootstrap");
            go.AddComponent<RollingSkyBootstrap>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == ScenePath);
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
            EditorUtility.DisplayDialog(
                "Rolling Sky hazır",
                "RollingSkyMain sahnesi oluşturuldu ve Build Settings'e eklendi.\n\nŞimdi Play düğmesine basın; splash ekranından oyun başlar.",
                "Tamam");
        }

        [MenuItem(MenuRoot + "Sahneyi Aç")]
        public static void OpenScene()
        {
            string absolute = Path.Combine(Application.dataPath, "RollingSky/Scenes/RollingSkyMain.unity");
            if (!File.Exists(absolute))
            {
                EditorUtility.DisplayDialog("Rolling Sky", "Sahne henüz kurulmamış. Önce 'Sahneyi Kur' menüsünü kullanın.", "Tamam");
                return;
            }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void EnsureFolder(string parent, string name)
        {
            string full = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
