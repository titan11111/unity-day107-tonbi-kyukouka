using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>Loads the Blender made models (Resources/Models/D107_*) and dresses the world with them.</summary>
    public static class Models
    {
        static Material vtx;
        public static Material Vertex { get { if (!vtx) vtx = new Material(Resources.Load<Shader>("TonbiShaders/Leaf")); return vtx; } }
        public static GameObject Spawn(string name, Transform parent)
        {
            var src = Resources.Load<GameObject>("Models/" + name);
            if (!src) { Debug.LogError("[Tonbi] missing model " + name); return null; }
            var go = Object.Instantiate(src, parent, false);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Vertex;
            return go;
        }
        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }
        public static MeshFilter Find(GameObject go, string prefix)
        {
            foreach (var f in go.GetComponentsInChildren<MeshFilter>(true)) if (f.name.StartsWith(prefix)) return f;
            return null;
        }
        /// <summary>Wraps a mesh in a joint whose axes follow frame, so it can be rotated without fighting the FBX rest rotation.</summary>
        public static Transform Pivot(string name, Transform mesh, Transform parent, Transform frame)
        {
            var p = new GameObject(name).transform; p.SetParent(parent, false);
            p.position = mesh.position; p.rotation = frame.rotation; mesh.SetParent(p, true); return p;
        }
    }

    /// <summary>Turns a person (snack target, road tourist or beach walker) into one of the four swimsuit adults.</summary>
    public static class SwimsuitSkin
    {
        static readonly string[] Men = { "Man30", "Man50" }, Women = { "Woman30", "Woman50" };
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        public static bool Apply(HumanRig rig, int seed)
        {
            if (!rig || !rig.root) return false;
            string who = (rig.female ? Women : Men)[(seed / 2) % 2];
            var src = Resources.Load<GameObject>("Models/D107_" + who + "_j");
            var tex = Resources.Load<Texture2D>("Models/D107_" + who + "_tex");
            if (!src || !tex) { Debug.LogError("[Tonbi] missing swimmer " + who); return false; }
            var model = rig.root;
            var keep = model.localRotation; model.localRotation = Quaternion.identity;
            Material mat;
            if (!mats.TryGetValue(who, out mat) || !mat)
            {
                mat = new Material(Shader.Find("Standard")); mat.mainTexture = tex; mat.SetFloat("_Glossiness", .08f);
                mat.EnableKeyword("_EMISSION"); mat.SetTexture("_EmissionMap", tex); mat.SetColor("_EmissionColor", new Color(.22f, .22f, .22f));
                mats[who] = mat;
            }

            var old = new List<GameObject>();
            foreach (var t in new[] { "Body", "LegL", "LegR", "ArmL", "ArmR", "Head" }) { var c = model.Find(t); if (c) old.Add(c.gameObject); }

            var inst = Object.Instantiate(src, model, false); inst.name = "Swimsuit";
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            var b = Models.BoundsOf(inst);
            float want = (rig.female ? 1.66f : 1.78f) * model.lossyScale.y * (1f + ((seed % 5) - 2) * .018f);
            inst.transform.localScale *= want / Mathf.Max(.1f, b.size.y);
            b = Models.BoundsOf(inst);
            inst.transform.position += model.position - new Vector3(b.center.x, b.min.y, b.center.z);

            string[] names = { "Body", "Head", "ArmL", "ForeL", "ArmR", "ForeR", "LegL", "ShinL", "LegR", "ShinR" };
            var mesh = new Dictionary<string, Transform>();
            foreach (var n in names) { var f = Models.Find(inst, n); if (!f) { Debug.LogError("[Tonbi] swimmer part " + n); Object.Destroy(inst); model.localRotation = keep; return false; } mesh[n] = f.transform; }
            Transform head = Models.Pivot("jHead", mesh["Head"], inst.transform, model);
            Transform aL = Models.Pivot("jArmL", mesh["ArmL"], inst.transform, model), fL = Models.Pivot("jForeL", mesh["ForeL"], aL, model);
            Transform aR = Models.Pivot("jArmR", mesh["ArmR"], inst.transform, model), fR = Models.Pivot("jForeR", mesh["ForeR"], aR, model);
            Transform lL = Models.Pivot("jLegL", mesh["LegL"], inst.transform, model), sL = Models.Pivot("jShinL", mesh["ShinL"], lL, model);
            Transform lR = Models.Pivot("jLegR", mesh["LegR"], inst.transform, model), sR = Models.Pivot("jShinR", mesh["ShinR"], lR, model);
            // make sure "left" joints are the ones on the model's left (-X)
            if (model.InverseTransformPoint(aL.position).x > model.InverseTransformPoint(aR.position).x)
            { var t = aL; aL = aR; aR = t; t = fL; fL = fR; fR = t; t = lL; lL = lR; lR = t; t = sL; sL = sR; sR = t; }

            if (rig.handR)   // the snack moves to the new right hand
            {
                var hand = fR.GetComponentInChildren<MeshFilter>();
                var hb = hand.GetComponent<Renderer>().bounds;
                rig.handR.SetParent(fR, false);
                rig.handR.position = new Vector3(hb.center.x, hb.min.y + .08f, hb.center.z) + model.forward * .22f;
            }
            foreach (var o in old) o.SetActive(false);
            rig.armLU = aL; rig.armLF = fL; rig.armRU = aR; rig.armRF = fR; rig.legL = lL; rig.legR = lR; rig.shinL = sL; rig.shinR = sR; rig.head = head; rig.pony = null;
            rig.restArm = 3f;
            model.localRotation = keep;
            return true;
        }
    }

    /// <summary>Six Blender snacks that replace the coloured ball in people's hands.</summary>
    public static class Snacks
    {
        public static readonly string[] Keys = { "Donut", "Soft", "Churros", "Potato", "Crepe", "Takoyaki" };
        public static void Show(Transform anchor, int index)
        {
            var r = anchor.GetComponent<MeshRenderer>(); if (r) r.enabled = false;
            foreach (Transform c in anchor) c.gameObject.SetActive(false);
            if (index < 0) return;
            var t = anchor.Find(Keys[index]);
            if (!t)
            {
                var go = Models.Spawn("D107_Food_" + Keys[index], anchor); if (!go) return;
                t = go.transform; go.name = Keys[index];
                var b = Models.BoundsOf(go);
                t.localScale *= .62f / Mathf.Max(.01f, Mathf.Max(b.size.x, b.size.y, b.size.z));
                b = Models.BoundsOf(go);
                t.position += anchor.position - b.center;
                anchor.gameObject.AddComponent<SnackUpright>();
            }
            t.gameObject.SetActive(true);
        }
    }
    /// <summary>Keeps a snack upright and slowly turning so it reads from the sky.</summary>
    public class SnackUpright : MonoBehaviour
    {
        void LateUpdate() { transform.rotation = Quaternion.Euler(0f, Time.time * 70f, 0f); }
    }

    /// <summary>Three broken wave crests that roll in along the curved shoreline and die as lacy foam.</summary>
    public class Surf : MonoBehaviour
    {
        const int Waves = 3, Cols = 221; const float X0 = -330f, Dx = 3f, Period = 8f;
        static readonly float[] Dz = { -4.5f, -1.5f, 0f, .45f, 1.5f, 2.6f };
        Mesh[] mesh; Vector3[][] v; Color[][] c;

        void Start()
        {
            var mat = new Material(Resources.Load<Shader>("TonbiShaders/Surf"));
            mesh = new Mesh[Waves]; v = new Vector3[Waves][]; c = new Color[Waves][];
            for (int w = 0; w < Waves; w++)
            {
                v[w] = new Vector3[Cols * Dz.Length]; c[w] = new Color[Cols * Dz.Length];
                var tri = new List<int>();
                for (int i = 0; i < Cols - 1; i++)
                    for (int j = 0; j < Dz.Length - 1; j++)
                    {
                        int a = i * Dz.Length + j, b = a + Dz.Length;
                        tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1);
                    }
                mesh[w] = new Mesh { name = "Surf" }; mesh[w].MarkDynamic();
                mesh[w].vertices = v[w]; mesh[w].colors = c[w]; mesh[w].triangles = tri.ToArray();
                mesh[w].bounds = new Bounds(new Vector3(0, 0, -30), new Vector3(700, 6, 140));
                var go = new GameObject("Wave"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh[w]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        void Update()
        {
            for (int w = 0; w < Waves; w++)
            {
                float p = Mathf.Repeat(Time.time / Period + w / (float)Waves, 1f);
                float dist = Mathf.Lerp(30f, -1.5f, Mathf.Pow(p, .85f));
                float rise = Mathf.Sin(Mathf.PI * Mathf.Clamp01(p * 1.12f));
                float foam = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.62f, .92f, p)), fade = Mathf.InverseLerp(1f, .86f, p) * Mathf.InverseLerp(0f, .18f, p);
                for (int i = 0; i < Cols; i++)
                {
                    float x = X0 + Dx * i;
                    float n = Mathf.PerlinNoise(x * .045f, w * 7.3f + 1f), m = Mathf.PerlinNoise(x * .16f, w * 3.1f);
                    float part = Mathf.Clamp01((n - .3f) * 2.6f);                 // crest is broken into separate stretches
                    float h = rise * (1f - foam * .9f) * (.25f + 1.15f * part);
                    float z = CoastalEnvironment.ShoreZ(x) - Mathf.Max(-1.5f, dist + (m - .5f) * 3.2f);
                    for (int j = 0; j < Dz.Length; j++)
                    {
                        int k = i * Dz.Length + j;
                        float y = j == 1 ? h * .62f : j == 2 ? h : j == 3 ? h * .55f : .04f;
                        v[w][k] = new Vector3(x, y + .02f, z + Dz[j] * (j >= 3 ? 1f + foam * 1.6f : 1f));
                        Color col; float al;
                        if (j == 0) { col = new Color(.10f, .55f, .62f); al = 0f; }
                        else if (j == 1) { col = new Color(.20f, .75f, .72f); al = .65f * part; }
                        else if (j == 2) { col = Color.white; al = .25f + .75f * part; }
                        else if (j == 3) { col = new Color(.93f, .98f, 1f); al = .9f * Mathf.Max(part, foam * .8f); }
                        else if (j == 4) { col = new Color(.96f, .99f, 1f); al = .85f * Mathf.Max(part * .7f, foam); }
                        else { col = Color.white; al = 0f; }
                        col.a = al * fade; c[w][k] = col;
                    }
                }
                mesh[w].vertices = v[w]; mesh[w].colors = c[w];
            }
        }
    }

    /// <summary>Water thrown up as separate falling drops (replaces the old white cone).</summary>
    public class SplashDrops : MonoBehaviour
    {
        static SplashDrops inst;
        struct Drop { public Transform t; public Vector3 vel; public float life, size; }
        Drop[] drops; int next;

        public static void Burst(Vector3 p, float size)
        {
            if (!inst) inst = new GameObject("Splash drops").AddComponent<SplashDrops>();
            inst.Emit(p, Mathf.Clamp(size, .4f, 1.8f));
        }
        void Awake()
        {
            var k = new MeshKit(); k.Ellipsoid(Vector3.zero, new Vector3(.5f, 1f, .5f), new Color(.86f, .95f, 1f), Matrix4x4.identity, 4, 6);
            var m = k.ToMesh("Drop"); var mat = TonbiMat.Lit(.6f);
            drops = new Drop[150];
            for (int i = 0; i < drops.Length; i++)
            {
                var go = new GameObject("Drop"); go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = mat; go.SetActive(false);
                drops[i].t = go.transform;
            }
        }
        void Emit(Vector3 p, float size)
        {
            for (int i = 0; i < 18; i++)
            {
                int n = next++ % drops.Length;
                float a = Random.value * Mathf.PI * 2f, side = Random.Range(.6f, 3.2f);
                drops[n].t.position = new Vector3(p.x, .05f, p.z) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .35f * size;
                drops[n].vel = new Vector3(Mathf.Cos(a) * side, Random.Range(2.5f, 6.5f), Mathf.Sin(a) * side) * Mathf.Sqrt(size);
                drops[n].size = Random.Range(.07f, .2f) * size; drops[n].life = 1.4f; drops[n].t.gameObject.SetActive(true);
            }
        }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            for (int i = 0; i < drops.Length; i++)
            {
                if (drops[i].life <= 0f) continue;
                drops[i].life -= dt; drops[i].vel.y -= 12f * dt; drops[i].t.position += drops[i].vel * dt;
                if (drops[i].t.position.y < 0f || drops[i].life <= 0f) { drops[i].life = 0f; drops[i].t.gameObject.SetActive(false); continue; }
                drops[i].t.rotation = Quaternion.FromToRotation(Vector3.up, drops[i].vel);
                float s = drops[i].size; drops[i].t.localScale = new Vector3(s, s * 1.7f, s);
            }
        }
    }

    /// <summary>Dresses every person after the saved scene and the road tourists exist.</summary>
    public class RealismSetup : MonoBehaviour
    {
        public int dressed;
        System.Collections.IEnumerator Start()
        {
            gameObject.AddComponent<Surf>();
            var perch = GameObject.Find("Weathered perch"); if (perch) perch.SetActive(false);   // the title shows a flying bird
            yield return null;
            var gm = GameManager.Instance;
            var done = new HashSet<HumanRig>(); int seed = 0;
            foreach (var h in gm.humans)
            {
                var rig = h.GetComponent<HumanRig>(); done.Add(rig);
                if (SwimsuitSkin.Apply(rig, seed++)) dressed++;
                if (h.HasFood) Snacks.Show(h.foodAnchor, h.foodIndex);
            }
            foreach (var rig in FindObjectsByType<HumanRig>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!done.Contains(rig) && rig.name != "Vigilante" && rig.name != "Beach walker" && SwimsuitSkin.Apply(rig, seed++))
                {
                    dressed++;
                    if (rig.handR) { var r = rig.handR.GetComponent<MeshRenderer>(); if (r && r.enabled) Snacks.Show(rig.handR, seed % 6); }
                }
        }
    }
}
