using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kagosuki.EditorTools
{
    /// <summary>
    /// メニュー「Kagosuki → セットアップ」で、
    /// ・Title / Main / Ending の各シーンに起動用の GameObject を置く
    /// ・Build Settings（Build Profiles）のシーン一覧をそろえる
    /// ・バランス調整用の GameBalance.asset を作る
    /// をまとめて行う。何度実行しても重複しない。
    /// </summary>
    public static class KagosukiSetup
    {
        const string SceneDir = "Assets/Scenes";
        const string ResourcesDir = "Assets/Kagosuki/Resources";

        static readonly (string scene, Type bootstrap)[] Scenes =
        {
            ("Title", typeof(TitleBootstrap)),
            ("Main", typeof(MainBootstrap)),
            ("Ending", typeof(EndingBootstrap)),
        };

        [MenuItem("Kagosuki/Setup")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory(SceneDir);
            Directory.CreateDirectory(ResourcesDir);

            foreach (var (scene, bootstrap) in Scenes)
                PrepareScene($"{SceneDir}/{scene}.unity", bootstrap);

            var buildScenes = new EditorBuildSettingsScene[Scenes.Length];
            for (int i = 0; i < Scenes.Length; i++)
                buildScenes[i] = new EditorBuildSettingsScene($"{SceneDir}/{Scenes[i].scene}.unity", true);
            EditorBuildSettings.scenes = buildScenes;

            const string balancePath = ResourcesDir + "/GameBalance.asset";
            if (AssetDatabase.LoadAssetAtPath<GameBalance>(balancePath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameBalance>(), balancePath);
            }
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene($"{SceneDir}/Title.unity", OpenSceneMode.Single);
            EditorUtility.DisplayDialog("Kagosuki",
                "セットアップが終わりました。\nTitle シーンを開いたので、▶（Play）を押して遊んでみてください。\n\n" +
                "数値の調整：Assets/Kagosuki/Resources/GameBalance", "OK");
        }

        static void PrepareScene(string path, Type bootstrap)
        {
            var scene = File.Exists(path)
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            if (UnityEngine.Object.FindAnyObjectByType(bootstrap) == null)
            {
                var go = new GameObject(bootstrap.Name);
                go.AddComponent(bootstrap);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
