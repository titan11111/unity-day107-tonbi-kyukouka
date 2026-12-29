#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tonbi.EditorTools
{
    /// <summary>Always start the saved game, even if an empty Untitled scene is open.</summary>
    [InitializeOnLoad]
    public static class TonbiStartup
    {
        const string ScenePath = "Assets/Scenes/TonbiPlayable.unity";

        static TonbiStartup()
        {
            EditorApplication.delayCall += ConfigureStartScene;
        }

        static void ConfigureStartScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ConfigureStartScene;
                return;
            }

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene != null && EditorSceneManager.playModeStartScene != scene)
                EditorSceneManager.playModeStartScene = scene;
        }

        [MenuItem("Tonbi/Open Game and Play")]
        public static void OpenAndPlay()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null)
            {
                Debug.LogError("[Tonbi] Create the game first with Tonbi > Build Playable Scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            ConfigureStartScene();
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
