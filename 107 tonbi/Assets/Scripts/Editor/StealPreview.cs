using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tonbi.EditorTools
{
    /// <summary>Tonbi/Steal Preview: close-ups of the moment a snack is snatched (man, woman, rain, talons).</summary>
    [InitializeOnLoad]
    public static class StealPreview
    {
        const string Key = "Tonbi.StealPreview"; static double at;
        static StealPreview() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }
        [MenuItem("Tonbi/Steal Preview")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/TonbiPlayable.unity");
            SessionState.SetBool(Key, true); at = 0; EditorApplication.update -= Tick; EditorApplication.update += Tick; EditorApplication.isPlaying = true;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
            if (at == 0) { at = EditorApplication.timeSinceStartup; return; }
            if (EditorApplication.timeSinceStartup - at < 4) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            try { Shoot(); } catch (System.Exception e) { Debug.LogException(e); }
            EditorApplication.isPlaying = false;
        }
        static void Shoot()
        {
            var gm = GameManager.Instance; gm.StartGame(); gm.enabled = false;
            var kite = Object.FindFirstObjectByType<HawkModel>();
            HumanAI man = null, woman = null;
            foreach (var h in gm.humans)
            {
                var r = h.GetComponent<HumanRig>(); if (h.name == "Vigilante" || !h.HasFood) continue;
                if (r.female) { if (!woman) woman = h; } else if (!man) man = h;
            }
            int n = 0;
            foreach (var h in new[] { man, woman })
                foreach (bool rain in new[] { false, true })
                {
                    string who = (n++ < 2 ? "man" : "woman") + (rain ? "_rain" : "");
                    WeatherSystem.Rain = rain ? 1f : 0f;
                    var rig = h.GetComponent<HumanRig>(); rig.autoAnimate = false;
                    h.ResetHuman(); h.act = HAct.Walk; gm.GiveFood(h);
                    var p = new Vector3(20f, h.transform.position.y * 0f, 30f); h.transform.position = p;
                    gm.bird.transform.position = p + new Vector3(2f, 9f, 11f);
                    float t = 0f; h.transform.rotation = Quaternion.identity;
                    var eye = p + new Vector3(2.6f, 2.1f, 5.2f);
                    rig.Animate(0.033f, h.state, h.act); h.PoseUmbrella(1f, rain);
                    Snap(who + "_0before", eye, p + Vector3.up * 1.3f);
                    h.foodIndex = -1; Snacks.Show(h.foodAnchor, -1); h.Stun();
                    int stage = 0;
                    float[] marks = { 0.6f, 1.4f, 2.5f };
                    while (stage < marks.Length)
                    {
                        h.Tick(0.033f, gm.bird, false, 0f, Vector3.down, false, 99f, false, null);
                        rig.Animate(0.033f, h.state, h.act); t += 0.033f;
                        if (t < marks[stage]) continue;
                        var c = h.transform.position;
                        Snap(who + "_" + (stage + 1), c + new Vector3(2.6f, 2.1f, 5.2f), c + Vector3.up * 1.3f);
                        stage++;
                    }
                    rig.autoAnimate = true; h.transform.position = new Vector3(-150f, 0f, 120f);
                }
            if (kite)
            {
                var pr = gm.GetComponent<CoastalPresentation>(); kite = pr.model; kite.gameObject.SetActive(true);
                foreach (var rr in kite.GetComponentsInChildren<Renderer>(true)) rr.enabled = true;
                pr.Capture(Color.magenta, false, "Donut");
                var k = kite.FootAnchor.position;
                foreach (var rr in kite.FootAnchor.GetComponentsInChildren<Renderer>(true)) Debug.Log("[Steal] talon " + rr.name + " active=" + rr.gameObject.activeInHierarchy + " size=" + rr.bounds.size.ToString("F3") + " off=" + (rr.bounds.center - k).ToString("F3") + " layer=" + rr.gameObject.layer);
                Snap("talons", k + kite.transform.rotation * new Vector3(1.6f, -0.5f, 2.2f), k);
            }
            int w = 0;
            foreach (var r in Object.FindObjectsByType<HumanRig>(FindObjectsSortMode.None))
            {
                if (r.name != "Beach walker" || w >= 10) continue;
                var c = r.transform.position; r.Animate(0.033f, HState.Walk, HAct.Walk);
                Snap("walker" + w++, c + r.transform.rotation * new Vector3(1.8f, 2.0f, 5.6f), c + Vector3.up * 1.2f);
            }
        }
        static void Snap(string name, Vector3 eye, Vector3 look)
        {
            foreach (var sm in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) sm.forceMatrixRecalculationPerRender = true;   // several poses are shot in one frame
            var go = new GameObject("shot"); var c = go.AddComponent<Camera>(); c.farClipPlane = 5200; c.fieldOfView = 38;
            go.transform.position = eye; go.transform.LookAt(look);
            var rt = new RenderTexture(600, 700, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
            var tx = new Texture2D(600, 700, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 600, 700), 0, 0); tx.Apply();
            System.IO.Directory.CreateDirectory("Shots/steal"); System.IO.File.WriteAllBytes("Shots/steal/" + name + ".png", tx.EncodeToPNG());
            RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(go);
        }
    }
}
