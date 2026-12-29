using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tonbi.EditorTools
{
    /// <summary>Tonbi/Ending Preview: portrait Game view, fills a haul, ends the round and saves Shots/end_*.png.</summary>
    [InitializeOnLoad]
    public static class EndingPreview
    {
        const string Key = "Tonbi.EndingPreview"; static double at; static int step;
        static EndingPreview() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }
        [MenuItem("Tonbi/Ending Preview")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/TonbiPlayable.unity");
            PlayModeWindow.SetCustomRenderingResolution(780, 1688, "Tonbi portrait");
            SessionState.SetBool(Key, true); at = 0; step = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
            double now = EditorApplication.timeSinceStartup; if (at == 0) { at = now; return; }
            double t = now - at; var gm = GameManager.Instance;
            if (step == 0 && t > 4) { gm.StartGame(); step = 1; }
            else if (step == 1 && t > 7) { ScreenCapture.CaptureScreenshot("Shots/end_play.png"); step = 2; }
            else if (step == 2 && t > 8)
            {
                for (int i = 0; i < 5; i++) gm.CatchFish("アジ", 130, Color.cyan, false, gm.bird.transform.position);
                for (int i = 0; i < 6; i++) gm.CatchWild("ノネズミ", 150, Color.yellow, "");
                for (int i = 0; i < 4; i++) gm.CatchWild("ガ", 50, Color.yellow, "");
                for (int i = 0; i < 6; i++) gm.haul.Add(Snacks.Keys[i]);
                typeof(GameManager).GetMethod("EndGame", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(gm, null); step = 3;
            }
            else if (step == 3 && t > 9.7) { ScreenCapture.CaptureScreenshot("Shots/end_pop.png"); step = 4; }
            else if (step == 4 && t > 16) { ScreenCapture.CaptureScreenshot("Shots/end_full.png"); step = 5; }
            else if (step == 5 && t > 18) { EditorApplication.update -= Tick; SessionState.SetBool(Key, false); EditorApplication.isPlaying = false; }
        }
    }
}
