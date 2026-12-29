using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>Mt. Fuji placement, the hill meadow behind the town (mice, hawk moths), fish shadows and walking swimmers.
    /// Everything is built at run time, so the saved scene does not need rebuilding.</summary>
    public class NatureLife : MonoBehaviour
    {
        public static NatureLife Instance;
        enum Kind { Mouse, Moth, Fish }
        class Prey { public Kind kind; public Transform t; public Vector3 home, pos; public float heading, timer, phase; public bool gone, hiding, sniff;
                     public Transform[] wings; public float[] wingSide; public Quaternion[] wr; }
        class Shoal { public Vector3 pos; public float heading; public Transform t; public Transform[] shadows; public float[] ph; }
        class Walker { public Transform root; public HumanRig rig; public float x, dir, speed, lane, pause; }

        readonly List<Prey> prey = new List<Prey>();
        readonly List<Shoal> shoals = new List<Shoal>();
        readonly List<Walker> walkers = new List<Walker>();
        readonly System.Random rng = new System.Random(1229);
        Transform root;
        float Rnd() { return (float)rng.NextDouble(); }
        float Range(float a, float b) { return a + (b - a) * Rnd(); }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            root = new GameObject("Nature life").transform;
            PlaceFuji(); BuildMeadow(); BuildShoals(); BuildWalkers();
            for (int i = 0; i < 10; i++) AddMouse();
            for (int i = 0; i < 10; i++) AddMoth();
        }

        // ------------------------------------------------------------ scenery
        /// <summary>Replaces the hazy baked Fuji with one whose colours (snow cap, gullies, crater) are painted in.</summary>
        void PlaceFuji()
        {
            var old = GameObject.Find("Fuji"); if (old) old.SetActive(false);
            var k = new MeshKit(); const int nu = 120, nv = 44; const float R = 1500f, H = 640f, topR = 85f;
            Vector3 c = new Vector3(-2100f, -1f, 900f), sun = new Vector3(.55f, .62f, -.2f).normalized;
            var p = new Vector3[nu, nv];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float t = j / (float)(nv - 1), a = i * Mathf.PI * 2f / nu;
                    float r = Mathf.Lerp(topR, R, Mathf.Pow(1f - t, 1.7f)) * (1f + .045f * Mathf.Sin(a * 17f + t * 4f) * t * (1f - t) * 4f);
                    float y = H * t - (j == nv - 1 ? 18f + 14f * Mathf.Sin(a * 5f) : 0f);
                    p[i, j] = c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }
            var id = new int[nu, nv];
            Color haze = new Color(.66f, .77f, .90f), foot = new Color(.20f, .32f, .34f), rock = new Color(.24f, .28f, .46f);
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float t = j / (float)(nv - 1), a = i * Mathf.PI * 2f / nu;
                    float line = .60f + .09f * Mathf.Abs(Mathf.Sin(a * 11f)) - .08f * Mathf.Abs(Mathf.Sin(a * 23f + 1f));
                    Vector3 n = new Vector3(Mathf.Cos(a), .75f, Mathf.Sin(a)).normalized;
                    float light = .72f + .38f * Mathf.Clamp01(Vector3.Dot(n, sun));
                    Color col = Color.Lerp(foot, rock, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.1f, .5f, t)));
                    col = Color.Lerp(col, new Color(.98f, .99f, 1f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(line - .015f, line + .015f, t))) * light;
                    col = Color.Lerp(col, haze, Mathf.Clamp01(.62f - t * 1.3f)); col.a = 1f;
                    id[i, j] = k.V(p[i, j], col);
                }
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < nu; i++)
                {
                    int i2 = (i + 1) % nu; float a = (i + .5f) * Mathf.PI * 2f / nu;
                    k.Quad(id[i, j], id[i2, j], id[i2, j + 1], id[i, j + 1], new Vector3(Mathf.Cos(a), .6f, Mathf.Sin(a)));
                }
            var fm = new Material(Resources.Load<Shader>("TonbiShaders/Painted"));      // colours exactly as painted
            MeshKit.Make("Mt Fuji (snow cap)", root, k, fm);
        }

        void BuildMeadow()
        {
            BuildMeadowFloor(); PlantMeadow();

            // wooded hills behind the meadow: peaked mounds bristling with cedar tips
            var hk = new MeshKit();
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = new Vector3(-275f + i * 50f + Range(-10f, 10f), 0f, Range(500f, 530f));
                float rad = Range(45f, 65f), high = Range(30f, 62f);
                Color g = Color.Lerp(new Color(.16f, .34f, .20f), new Color(.30f, .46f, .24f), Rnd());
                hk.Loft(new[] { new Ring(at, rad, rad * .7f, g), new Ring(at + Vector3.up * high * .45f, rad * .62f, rad * .45f, g),
                    new Ring(at + Vector3.up * high * .82f, rad * .28f, rad * .2f, g), new Ring(at + Vector3.up * high, 2f, 2f, g) }, 0, 18, Matrix4x4.identity);
                for (int n = 0; n < 55; n++)
                {
                    float t = Range(.05f, .75f), a = Range(3.6f, 5.8f), rr = rad * (1f - t * .92f);
                    Vector3 q = at + new Vector3(Mathf.Cos(a) * rr, high * t, Mathf.Sin(a) * rr * .7f);
                    hk.Loft(new[] { new Ring(q, 2.6f, 2.6f, g * .8f), new Ring(q + Vector3.up * Range(6f, 9f), .1f, .1f, g) }, 0, 5, Matrix4x4.identity);
                }
            }
            MeshKit.Make("Satoyama hills", root, hk, TonbiMat.Lit(.05f));

            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var t = new GameObject("Meadow tree"); t.transform.SetParent(root, false);
                t.transform.position = new Vector3(side * Range(70f, 180f), 0f, Range(300f, 440f));
                var tk = new MeshKit(); Color trunk = new Color(.35f, .24f, .15f), leaf = Color.Lerp(new Color(.15f, .40f, .18f), new Color(.30f, .52f, .2f), Rnd());
                tk.Loft(new[] { new Ring(Vector3.zero, .5f, .5f, trunk), new Ring(new Vector3(0, 4f, 0), .3f, .3f, trunk) }, 0, 7, Matrix4x4.identity);
                tk.Ellipsoid(new Vector3(0, 6f, 0), new Vector3(3f, 3.2f, 3f), leaf, Matrix4x4.identity, 7, 10);
                MeshKit.Make("Mesh", t.transform, tk, TonbiMat.Lit(.05f));
                var to = t.AddComponent<TreeObstacle>(); to.r = 3f; to.h = 9f;
            }
        }

        void BuildMeadowFloor()
        {
            const int nx = 105, nz = 41; var k = new MeshKit(); var id = new int[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = -260f + i * 5f, z = 291f + j * 4.9f;
                    Color c = Color.Lerp(new Color(.24f, .42f, .17f), new Color(.52f, .62f, .27f), Mathf.PerlinNoise(x * .045f, z * .045f) * 1.5f - .25f);
                    float path = Mathf.Abs(z - 362f - Mathf.Sin(x * .035f) * 26f);
                    c = Color.Lerp(new Color(.62f, .52f, .34f), c, Mathf.InverseLerp(2.5f, 7f, path));
                    c *= .9f + .2f * Mathf.PerlinNoise(x * .31f, z * .31f); c.a = 1f;
                    id[i, j] = k.V(new Vector3(x, .06f, z), c);
                }
            for (int i = 0; i < nx - 1; i++)
                for (int j = 0; j < nz - 1; j++) k.Quad(id[i, j], id[i + 1, j], id[i + 1, j + 1], id[i, j + 1], Vector3.up);
            MeshKit.Make("Satoyama meadow", root, k, Models.Vertex);
        }

        /// <summary>Grass, pampas grass, flowers and rocks modelled in Blender, merged into a few big meshes.</summary>
        void PlantMeadow()
        {
            Scatter("Grass", 1300, 1.3f, 2.4f, 0f); Scatter("Susuki", 190, 1f, 1.6f, 1f); Scatter("FlowerW", 16, 1.2f, 1.8f, 0f);
            Scatter("FlowerY", 16, 1.2f, 1.8f, 0f); Scatter("FlowerP", 12, 1.2f, 1.8f, 0f); Scatter("Rock", 30, 1f, 2.8f, 0f);
        }
        void Scatter(string veg, int count, float s0, float s1, float clump)
        {
            var src = Resources.Load<GameObject>("Models/D107_Veg_" + veg);
            var mf = src ? src.GetComponentInChildren<MeshFilter>() : null;
            if (!mf || !mf.sharedMesh.isReadable) { Debug.LogError("[Tonbi] vegetation not readable " + veg); return; }
            var basis = mf.transform.localToWorldMatrix;
            var chunks = new List<CombineInstance>[4]; for (int i = 0; i < 4; i++) chunks[i] = new List<CombineInstance>();
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new Vector3(Range(-180f, 180f), 0f, Range(296f, 440f));
                if (clump > 0f) p = new Vector3(Mathf.Round(p.x / 30f) * 30f + Range(-9f, 9f), 0f, p.z);
                var m = Matrix4x4.TRS(p, Quaternion.Euler(0, Rnd() * 360f, 0), Vector3.one * Range(s0, s1));
                chunks[Mathf.Clamp((int)((p.x + 180f) / 90f), 0, 3)].Add(new CombineInstance { mesh = mf.sharedMesh, transform = m * basis });
            }
            foreach (var list in chunks)
            {
                if (list.Count == 0) continue;
                var mesh = new Mesh { name = veg, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(list.ToArray(), true, true);
                var go = new GameObject("Veg " + veg); go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Models.Vertex; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------ prey
        void AddMouse()
        {
            var p = new Prey { kind = Kind.Mouse, phase = Rnd() * 6.28f };
            p.t = new GameObject("Field mouse").transform; p.t.SetParent(root, false);
            var go = Models.Spawn("D107_Mouse", p.t); if (!go) return;
            go.transform.localScale *= 1.9f / Mathf.Max(.01f, Models.BoundsOf(go).size.z);
            var b = Models.BoundsOf(go); go.transform.position += new Vector3(0, -b.min.y, 0);
            var legs = new List<Transform>();
            foreach (var n in new[] { "LegFL", "LegFR", "LegBL", "LegBR" }) { var f = Models.Find(go, n); if (f) legs.Add(Models.Pivot("j" + n, f.transform, go.transform, p.t)); }
            var tail = Models.Find(go, "Tail");
            if (tail) legs.Add(Models.Pivot("jTail", tail.transform, go.transform, p.t));
            p.wings = legs.ToArray(); prey.Add(p); Respawn(p);
        }
        void AddMoth()
        {
            var p = new Prey { kind = Kind.Moth, phase = Rnd() * 6.28f };
            p.t = new GameObject("Hawk moth").transform; p.t.SetParent(root, false);
            var go = Models.Spawn("D107_Moth", p.t); if (!go) return;
            go.transform.localScale *= 2.2f / Mathf.Max(.01f, Models.BoundsOf(go).size.x);
            var b = Models.BoundsOf(go); go.transform.position -= b.center;
            var w = new List<Transform>(); var side = new List<float>();
            foreach (var n in new[] { "WingFL", "WingHL", "WingFR", "WingHR" })
            {
                var f = Models.Find(go, n); if (!f) continue;
                var j = Models.Pivot("j" + n, f.transform, go.transform, p.t);
                side.Add(Mathf.Sign(p.t.InverseTransformPoint(f.GetComponent<Renderer>().bounds.center).x)); w.Add(j);
            }
            p.wings = w.ToArray(); p.wingSide = side.ToArray(); p.wr = new Quaternion[w.Count];
            for (int i = 0; i < w.Count; i++) p.wr[i] = w[i].localRotation;
            prey.Add(p); Respawn(p);
        }
        void AddShoalFish()
        {
            var p = new Prey { kind = Kind.Fish, phase = Rnd() * 6.28f };
            p.t = new GameObject("Shoal fish").transform; p.t.SetParent(root, false);
            var go = Models.Spawn("D107_Fish", p.t); if (go) go.transform.localScale *= 1.6f / Mathf.Max(.01f, Models.BoundsOf(go).size.z);
            prey.Add(p);
        }

        void Respawn(Prey p)
        {
            p.gone = false; p.hiding = false; p.t.gameObject.SetActive(true);
            p.home = new Vector3(Range(-130f, 130f), 0f, Range(305f, 415f));
            p.pos = p.home + (p.kind == Kind.Moth ? Vector3.up * Range(3f, 8f) : Vector3.up * .08f);
            p.heading = Rnd() * 360f; p.timer = Range(2f, 6f);
        }

        // ------------------------------------------------------------ fish shadows
        static Mesh ShadowQuad()
        {
            const int n = 10; var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var tri = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);                       // 0 head (+Z) -> 1 tail
                v[i * 2] = new Vector3(-.5f, 0, .5f - t); v[i * 2 + 1] = new Vector3(.5f, 0, .5f - t);
                uv[i * 2] = new Vector2(0, t); uv[i * 2 + 1] = new Vector2(1, t);
                if (i < n - 1) { int a = i * 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            }
            var m = new Mesh { name = "FishShadow", vertices = v, uv = uv, triangles = tri.ToArray() }; m.RecalculateBounds(); m.RecalculateNormals(); return m;
        }
        void BuildShoals()
        {
            var mesh = ShadowQuad();
            var mat = new Material(Resources.Load<Shader>("TonbiShaders/FishShadow"));
            mat.mainTexture = Resources.Load<Texture2D>("Models/D107_FishShadow");
            var block = new MaterialPropertyBlock();
            for (int s = 0; s < 7; s++)
            {
                float x = -180f + s * 60f;
                var sh = new Shoal { pos = new Vector3(x, .06f, CoastalEnvironment.ShoreZ(x) - Range(30f, 75f)), heading = Rnd() * 360f, shadows = new Transform[13], ph = new float[13] };
                sh.t = new GameObject("Shoal").transform; sh.t.SetParent(root, false);
                for (int i = 0; i < sh.shadows.Length; i++)
                {
                    var g = new GameObject("Shadow"); g.transform.SetParent(sh.t, false);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    block.SetFloat("_Phase", Rnd() * 6.28f); r.SetPropertyBlock(block);
                    sh.ph[i] = Rnd() * 6.28f;
                    g.transform.localPosition = new Vector3(Range(-6f, 6f), 0, Range(-8f, 8f));
                    float len = Range(3.4f, 5.4f); g.transform.localScale = new Vector3(len * .48f, 1f, len);
                    sh.shadows[i] = g.transform;
                }
                shoals.Add(sh);
                AddShoalFish();
            }
        }

        // ------------------------------------------------------------ walkers on the beach (scenery, never targets)
        void BuildWalkers()
        {
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("Beach walker"); go.transform.SetParent(root, false);
                var rig = go.AddComponent<HumanRig>(); rig.female = i % 2 == 1; rig.autoAnimate = false;
                rig.root = new GameObject("Model").transform; rig.root.SetParent(go.transform, false); rig.root.localScale = Vector3.one * 1.4f;
                if (!SwimsuitSkin.Apply(rig, i)) continue;
                walkers.Add(new Walker { root = go.transform, rig = rig, x = -160f + i * 34f + Range(-8f, 8f),
                    dir = Rnd() < .5f ? -1f : 1f, speed = Range(1.0f, 1.9f), lane = Range(4f, 13f) });
            }
        }

        /// <summary>Everything that can be hunted right now, for the hawk-eye markers.</summary>
        public void Targets(List<KeyValuePair<Vector3, string>> list)
        {
            foreach (var p in prey)
                if (!p.gone && !p.hiding) list.Add(new KeyValuePair<Vector3, string>(p.pos, p.kind == Kind.Mouse ? "Mouse" : p.kind == Kind.Moth ? "Moth" : "Fish"));
        }

        public int WalkerCount { get { return walkers.Count; } }

        // ------------------------------------------------------------ simulation
        public int MouseCount, MothCount, ShoalCount;
        public void ResetAll() { MouseCount = MothCount = ShoalCount = 0; foreach (var p in prey) { if (p.kind == Kind.Fish) { p.gone = false; p.t.gameObject.SetActive(true); } else Respawn(p); } }

        void Update()
        {
            var gm = GameManager.Instance; if (gm == null || gm.bird == null) return;
            float dt = Mathf.Min(gm.SimDt > 0f ? gm.SimDt : Time.deltaTime, .05f), now = Time.time;
            foreach (var s in shoals)
            {
                s.heading += (Mathf.PerlinNoise(s.pos.z * .03f, now * .15f) - .5f) * 90f * dt;
                Vector3 d = Quaternion.Euler(0, s.heading, 0) * Vector3.forward;
                s.pos += d * 3f * dt;
                float depth = CoastalEnvironment.ShoreZ(s.pos.x) - s.pos.z;
                if (depth < 14f || depth > 85f || Mathf.Abs(s.pos.x) > 205f)
                {
                    float hx = Mathf.Clamp(s.pos.x, -180f, 180f) * .7f, hz = CoastalEnvironment.ShoreZ(hx) - 45f;
                    s.heading = Mathf.MoveTowardsAngle(s.heading, Mathf.Atan2(hx - s.pos.x, hz - s.pos.z) * Mathf.Rad2Deg, 100f * dt);
                }
                s.t.position = s.pos; s.t.rotation = Quaternion.Euler(0, s.heading, 0);
                for (int i = 0; i < s.shadows.Length; i++) s.shadows[i].localRotation = Quaternion.Euler(0, Mathf.Sin(now * 7f + s.ph[i]) * 11f, 0);
            }

            var bird = gm.bird; bool canCatch = gm.playing && !bird.Standing && bird.diving;           // prey is only taken in a dive
            Vector3 t0 = bird.prevPos + Vector3.down * 1.1f, t1 = bird.transform.position + Vector3.down * 1.1f;
            int fishIndex = 0;
            foreach (var p in prey)
            {
                Shoal shoal = p.kind == Kind.Fish && shoals.Count > 0 ? shoals[fishIndex++ % shoals.Count] : null;
                if (p.gone) { p.timer -= dt; if (p.timer <= 0f) { if (p.kind == Kind.Fish) { p.gone = false; p.t.gameObject.SetActive(true); } else Respawn(p); } continue; }
                if (p.kind == Kind.Fish)
                {
                    if (shoal == null) continue;
                    p.pos = shoal.pos + Vector3.up * (-.02f + .06f * Mathf.Sin(now * 3f + p.phase));
                    p.t.position = p.pos; p.t.rotation = Quaternion.Euler(0, shoal.heading + Mathf.Sin(now * 9f + p.phase) * 8f, 0);
                }
                else if (p.kind == Kind.Mouse)
                {
                    p.timer -= dt;
                    if (p.timer <= 0f)
                    {   // scurry -> stop and sniff -> sometimes slip into the grass
                        if (p.hiding) { p.hiding = false; p.sniff = false; p.timer = Range(2f, 4f); }
                        else if (!p.sniff) { p.sniff = true; p.timer = Range(.7f, 1.8f); }
                        else { p.sniff = false; p.hiding = Rnd() < .25f; p.timer = p.hiding ? Range(1f, 2f) : Range(1.5f, 4f); }
                        p.heading = Rnd() * 360f; p.t.gameObject.SetActive(!p.hiding);
                    }
                    if (p.hiding) continue;
                    if (Vector3.Distance(p.pos, p.home) > 9f) p.heading = Mathf.Atan2(p.home.x - p.pos.x, p.home.z - p.pos.z) * Mathf.Rad2Deg;
                    if (!p.sniff) p.pos += Quaternion.Euler(0, p.heading, 0) * Vector3.forward * 4.2f * dt;
                    float run = p.sniff ? 0f : Mathf.Sin(now * 24f + p.phase);
                    p.t.position = p.pos + Vector3.up * Mathf.Abs(run) * .14f;
                    float nod = p.sniff ? -14f + Mathf.Sin(now * 11f) * 4f : run * 5f;
                    p.t.rotation = Quaternion.Slerp(p.t.rotation, Quaternion.Euler(nod, p.heading, 0), dt * 14f);
                    for (int i = 0; i < p.wings.Length; i++)
                        p.wings[i].localRotation = i < 4 ? Quaternion.Euler(run * (i < 2 ? 42f : -42f), 0, 0) : Quaternion.Euler(0, Mathf.Sin(now * 5f + p.phase) * 18f, 0);
                }
                else
                {
                    p.heading += (Mathf.PerlinNoise(p.phase, now * .9f) - .5f) * 420f * dt;
                    if (Vector3.Distance(new Vector3(p.pos.x, 0, p.pos.z), p.home) > 14f) p.heading = Mathf.Atan2(p.home.x - p.pos.x, p.home.z - p.pos.z) * Mathf.Rad2Deg;
                    p.pos += Quaternion.Euler(0, p.heading, 0) * Vector3.forward * 4f * dt;
                    p.pos.y = Mathf.Clamp(p.pos.y + Mathf.Sin(now * 4.3f + p.phase) * 3f * dt, 2f, 10f);
                    p.t.position = p.pos; p.t.rotation = Quaternion.Euler(-22f, p.heading, Mathf.Sin(now * 3f + p.phase) * 12f);
                    float flap = Mathf.Sin(now * 26f + p.phase) * 52f + 8f;
                    for (int i = 0; i < p.wings.Length; i++) p.wings[i].localRotation = p.wr[i] * Quaternion.Euler(0, 0, flap * p.wingSide[i]);
                }

                if (!canCatch || SegDist(t0, t1, p.pos) > 3.1f) continue;
                if (p.kind == Kind.Mouse) MouseCount++; else if (p.kind == Kind.Moth) MothCount++; else ShoalCount++;
                if (p.kind == Kind.Mouse) gm.CatchWild("ノネズミ", 150, new Color(.62f, .45f, .28f), " 山の狩り");
                else if (p.kind == Kind.Moth) gm.CatchWild("ガ", 50, new Color(.75f, .66f, .45f), " 空中でパクッ");
                else { gm.CatchWild("サカナ", 100, new Color(.25f, .65f, .75f), " 魚影キャッチ"); if (FishSchool.Instance) FishSchool.Instance.Splashed(p.pos, 1f); }
                p.gone = true; p.timer = Range(5f, 9f); p.t.gameObject.SetActive(false);
            }

            foreach (var w in walkers)
            {
                if (w.pause > 0f) w.pause -= dt;
                else
                {
                    w.x += w.dir * w.speed * dt;
                    if (Mathf.Abs(w.x) > 175f) w.dir = -Mathf.Sign(w.x);
                    if (Rnd() < dt * .06f) w.pause = Range(2f, 4.5f);
                    else if (Rnd() < dt * .03f) w.dir = -w.dir;
                }
                float z = CoastalEnvironment.ShoreZ(w.x) + w.lane;
                Vector3 move = new Vector3(w.dir, 0f, CoastalEnvironment.ShoreZ(w.x + w.dir) - CoastalEnvironment.ShoreZ(w.x));
                w.root.position = new Vector3(w.x, 0f, z);
                w.root.rotation = Quaternion.Slerp(w.root.rotation, w.pause > 0f ? Quaternion.Euler(0, 180f, 0) : Quaternion.LookRotation(move), dt * 6f);
                w.rig.Animate(dt, HState.Walk, HAct.Walk);
                if (w.pause > 0f && w.rig.armRU) w.rig.armRU.localRotation = Quaternion.Euler(0, 0, 148f + Mathf.Sin(now * 8f) * 18f);   // wave at the bird
            }
        }

        /// <summary>Best prey inside the bird's forward cone, scored the same way as the people lock.</summary>
        public bool Lock(Vector3 from, Vector3 forward, out Vector3 pos, out float score)
        {
            pos = Vector3.zero; score = 1e9f;
            foreach (var p in prey)
            {
                if (p.gone || p.hiding) continue;
                Vector3 d = p.pos - from; float dist = d.magnitude; if (dist > 110f || dist < 1f) continue;
                float dot = Vector3.Dot(d, forward) / dist; if (dot < .6f) continue;
                float sc = dist * (2.3f - dot); if (sc < score) { score = sc; pos = p.pos + Vector3.up * .9f; }
            }
            return score < 1e9f;
        }

        /// <summary>Nearest meadow prey within 150 m (for the HUD marker).</summary>
        public bool Nearest(Vector3 from, out Vector3 pos, out string label, out float dist)
        {
            pos = Vector3.zero; label = ""; dist = 150f; bool found = false;
            foreach (var p in prey)
            {
                if (p.gone || p.hiding || p.kind == Kind.Fish) continue;
                float d = Vector3.Distance(from, p.pos);
                if (d < dist) { dist = d; pos = p.pos; label = p.kind == Kind.Mouse ? "ノネズミ" : "ガ"; found = true; }
            }
            return found;
        }

        static float SegDist(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a; float l2 = Mathf.Max(ab.sqrMagnitude, 1e-6f); float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return Vector3.Distance(a + ab * t, p);
        }
    }
}
