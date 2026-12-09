using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KotatsuGame.EditorTools
{
    /// <summary>
    /// One-click project setup. Runs once automatically after the folder is imported,
    /// and again from the menu "Kotatsu / Setup".
    /// Creates the two base materials, the game scene, adds it to Build Settings and sets WebGL options.
    /// </summary>
    [InitializeOnLoad]
    public static class KotatsuSetup
    {
        const string Dir = "Assets/KotatsuGame";
        const string ScenePath = Dir + "/Kotatsu.unity";

        static KotatsuSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ScenePath) || SessionState.GetBool("kotatsu_setup_tried", false)) return;
                SessionState.SetBool("kotatsu_setup_tried", true);
                Setup();
            };
        }

        [MenuItem("Kotatsu/Setup (シーン・マテリアル・WebGL設定を作る)")]
        public static void Setup()
        {
            Directory.CreateDirectory(Dir + "/Resources");
            EnsureMaterial("KotatsuLit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Lit", "Standard");
            EnsureMaterial("KotatsuUnlit", "Universal Render Pipeline/Unlit", "Unlit/Color");

            if (!File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Kotatsu Game").AddComponent<GameManager>();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else if (EditorSceneManager.GetActiveScene().path != ScenePath && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(ScenePath);
            }

            var scenes = new List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();

            // Web: gzip with fallback works on almost any host (itch.io, unityroom, GitHub Pages...)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.stripEngineCode = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Kotatsu] Setup done. Press Play in " + ScenePath);
        }

        static void EnsureMaterial(string name, params string[] shaderNames)
        {
            string path = Dir + "/Resources/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = null;
            foreach (var n in shaderNames)
            {
                shader = Shader.Find(n);
                if (shader != null) break;
            }
            if (shader == null)
            {
                Debug.LogError("[Kotatsu] No suitable shader found for " + name + ". Is this a URP project?");
                return;
            }
            var m = new Material(shader) { enableInstancing = true };
            AssetDatabase.CreateAsset(m, path);
        }
    }
}
