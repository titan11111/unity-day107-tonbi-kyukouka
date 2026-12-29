#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tonbi.EditorTools
{
    /// <summary>Tonbi/Nature Check: play the saved scene, verify prey catching rules, save screenshots to Shots/.</summary>
    [InitializeOnLoad]
    public static class NatureChecks
    {
        const string Key = "Tonbi.NatureCheck"; static double at;
        static NatureChecks() { if (SessionState.GetBool(Key, false)) EditorApplication.update += Tick; }
        [MenuItem("Tonbi/Nature Check")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/TonbiPlayable.unity");
            SessionState.SetBool(Key, true); EditorApplication.update -= Tick; EditorApplication.update += Tick; at = 0; EditorApplication.isPlaying = true;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            Application.runInBackground = true; EditorApplication.QueuePlayerLoopUpdate();
            if (at == 0) { at = EditorApplication.timeSinceStartup; return; }
            if (EditorApplication.timeSinceStartup - at < 4) return;
            EditorApplication.update -= Tick; SessionState.SetBool(Key, false);
            var log = new StringBuilder();
            try { Check(log); } catch (System.Exception e) { log.AppendLine("EXCEPTION " + e); }
            System.IO.Directory.CreateDirectory("Shots"); System.IO.File.WriteAllText("Shots/nature_check.txt", log.ToString());
            EditorApplication.isPlaying = false;
        }
        static void Check(StringBuilder log)
        {
            var gm = GameManager.Instance; var nl = NatureLife.Instance;
            log.AppendLine("gm=" + (bool)gm + " nature=" + (bool)nl);
            gm.StartGame();
            var bf = BindingFlags.NonPublic | BindingFlags.Instance;
            var list = (IList)typeof(NatureLife).GetField("prey", bf).GetValue(nl);
            var update = typeof(NatureLife).GetMethod("Update", bf);
            var walkers = (IList)typeof(NatureLife).GetField("walkers", bf).GetValue(nl);
            log.AppendLine("prey=" + list.Count + " swimmers=" + walkers.Count);
            var done = new System.Collections.Generic.HashSet<string>();
            foreach (var p in list)
            {
                var t = p.GetType(); string kind = t.GetField("kind").GetValue(p).ToString(); if (!done.Add(kind)) continue;
                t.GetField("hiding").SetValue(p, false); ((Transform)t.GetField("t").GetValue(p)).gameObject.SetActive(true);
                foreach (bool dive in new[] { false, true })
                {
                    var pos = (Vector3)t.GetField("pos").GetValue(p);
                    gm.bird.transform.position = pos + Vector3.up * 1.1f; gm.bird.prevPos = gm.bird.transform.position; gm.bird.diving = dive;
                    int before = gm.score; update.Invoke(nl, null);
                    log.AppendLine(kind + " dive=" + dive + " gained=" + (gm.score - before));
                }
                int again = gm.score; update.Invoke(nl, null); log.AppendLine(kind + " second-time gained=" + (gm.score - again));
            }
            foreach (var r in GameObject.Find("Nature life").GetComponentsInChildren<Renderer>())
                if (!r.sharedMaterial || !r.sharedMaterial.shader || !r.sharedMaterial.shader.isSupported) { log.AppendLine("BAD MATERIAL " + r.name); break; }
            var first = (Transform)walkers[0].GetType().GetField("root").GetValue(walkers[0]);
            var w = first.position;
            Shot("people", w + new Vector3(2.5f, 1.8f, -5f), w + Vector3.up);
            gm.bird.transform.position = new Vector3(400, 80, 100); var hm = gm.bird.GetComponentInChildren<Renderer>(); var hp = gm.humans[0].transform;
            foreach (var hr in GameObject.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (hr.transform.root == gm.bird.transform.root && hr.transform.IsChildOf(gm.bird.transform)) hr.enabled = false;
            var kite = GameObject.FindFirstObjectByType<HawkModel>(); if (kite) kite.gameObject.SetActive(false); var rs = gm.GetComponent<RealismSetup>();
            log.AppendLine("dressed=" + (rs ? rs.dressed : -1) + " humans=" + gm.humans.Count);
            Shot("target", hp.position + hp.forward * 4.5f + Vector3.up * 2.2f, hp.position + Vector3.up * 1.2f);
            Shot("target_side", hp.position + hp.right * 4.5f + Vector3.up * 1.6f, hp.position + Vector3.up * 1.2f);
            object moth = null; foreach (var p in list) if (p.GetType().GetField("kind").GetValue(p).ToString() == "Moth") { moth = p; break; }
            var mo = (Transform)moth.GetType().GetField("t").GetValue(moth); mo.gameObject.SetActive(true);
            Shot("moth", mo.position + new Vector3(1.5f, 2f, -2.5f), mo.position);
            Shot("surf", new Vector3(20, 9, CoastalEnvironment.ShoreZ(20) + 12), new Vector3(0, 0, CoastalEnvironment.ShoreZ(0) - 14));
            Shot("meadow", new Vector3(0, 16, 275), new Vector3(0, 0, 350));
            Shot("sea", new Vector3(-60, 30, -5), new Vector3(-60, 0, CoastalEnvironment.ShoreZ(-60) - 45));
            var fg = GameObject.Find("Mt Fuji (snow cap)"); var cols = fg.GetComponent<MeshFilter>().sharedMesh.colors;
            log.AppendLine("fuji shader=" + fg.GetComponent<Renderer>().sharedMaterial.shader.name + " foot=" + cols[0] + " mid=" + cols[120 * 18] + " top=" + cols[cols.Length - 1] + " space=" + QualitySettings.activeColorSpace + " old=" + (bool)GameObject.Find("Fuji"));
            Shot("fuji_near", new Vector3(-300, 200, 900), new Vector3(-2100, 320, 900));
            Shot("fuji", new Vector3(100, 45, 20), new Vector3(-2100, 250, 900));
            object mouse = null; foreach (var p in list) if (p.GetType().GetField("kind").GetValue(p).ToString() == "Mouse") { mouse = p; break; }
            var mt = (Transform)mouse.GetType().GetField("t").GetValue(mouse); mt.gameObject.SetActive(true); mt.position = (Vector3)mouse.GetType().GetField("pos").GetValue(mouse);
            Shot("mouse", mt.position + new Vector3(1.5f, 1f, -2f), mt.position);
        }
        static void Shot(string name, Vector3 eye, Vector3 look)
        {
            var go = new GameObject("shot"); var c = go.AddComponent<Camera>(); c.farClipPlane = 5200; c.fieldOfView = 55;
            go.transform.position = eye; go.transform.LookAt(look);
            var rt = new RenderTexture(900, 700, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
            var tx = new Texture2D(900, 700, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tx.Apply();
            System.IO.Directory.CreateDirectory("Shots"); System.IO.File.WriteAllBytes("Shots/" + name + ".png", tx.EncodeToPNG());
            RenderTexture.active = null; c.targetTexture = null; Object.DestroyImmediate(go);
        }
    }
}
#endif
