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
        class Prey { public Kind kind; public Transform t; public Vector3 home, pos; public float heading, timer, phase; public bool gone, hiding;
                     public Transform[] wings; public Vector3[] wp; public Quaternion[] wr; }
        class Shoal { public Vector3 pos; public float heading; public Transform t; public Transform[] shadows; public float[] ph; }
        class Walker { public Transform root; public Transform[] limbs; public Quaternion[] rest; public float x, dir, speed, lane, pause, step; }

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
            for (int i = 0; i < 10; i++) AddPrey(Kind.Mouse, "Mountain_Mouse", 1.5f);
            for (int i = 0; i < 10; i++) AddPrey(Kind.Moth, "Mountain_Hawkmoth", 1.4f);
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
            var k = new MeshKit();
            Color grass = new Color(.34f, .55f, .24f), dry = new Color(.55f, .62f, .28f), rock = new Color(.50f, .49f, .46f);
            k.Box(new Vector3(0f, .02f, 389f), new Vector3(520f, .06f, 196f), grass, Matrix4x4.identity);
            for (int i = 0; i < 900; i++)
            {
                Vector3 p = new Vector3(Range(-175f, 175f), 0f, Range(296f, 436f));
                Color c = Color.Lerp(new Color(.20f, .42f, .16f), dry, Rnd());
                for (int b = 0; b < 3; b++)
                {
                    Vector3 q = p + new Vector3(Range(-.8f, .8f), 0f, Range(-.8f, .8f));
                    k.Loft(new[] { new Ring(q, .28f, .12f, c), new Ring(q + new Vector3(Range(-.3f, .3f), Range(.7f, 1.3f), 0f), .02f, .02f, c) }, 0, 4, Matrix4x4.identity);
                }
            }
            for (int i = 0; i < 34; i++)
                k.Ellipsoid(new Vector3(Range(-170f, 170f), .2f, Range(300f, 432f)), new Vector3(Range(.8f, 2.2f), Range(.5f, 1.2f), Range(.8f, 2f)), rock, Matrix4x4.identity, 5, 8);
            MeshKit.Make("Satoyama meadow", root, k, TonbiMat.Lit(.05f));
            var fk = new MeshKit();
            Color[] petals = { new Color(1f, .93f, .35f), new Color(1f, .62f, .72f), new Color(.97f, .97f, 1f) };
            for (int i = 0; i < 420; i++)
                fk.Ellipsoid(new Vector3(Range(-170f, 170f), .55f, Range(296f, 440f)), new Vector3(.3f, .18f, .3f), petals[i % 3], Matrix4x4.identity, 3, 5);
            MeshKit.Make("Meadow flowers", root, fk, TonbiMat.Lit(.05f));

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

        // ------------------------------------------------------------ models
        /// <summary>Loads an FBX into a holder whose longest side is size metres and whose nose (if named) points to +Z.</summary>
        Transform Model(string name, float size, string noseName, string bodyName)
        {
            var src = Resources.Load<GameObject>("Models/" + name);
            if (!src) { Debug.LogError("[Tonbi] missing model " + name); return null; }
            var holder = new GameObject(name).transform; holder.SetParent(root, false);
            var m = Instantiate(src, holder).transform;
            var rs = m.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return holder;
            Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float k = size / Mathf.Max(.001f, Mathf.Max(b.size.x, b.size.y, b.size.z));
            Renderer nose = null, body = null;
            foreach (var r in rs) { if (noseName != null && r.name == noseName) nose = r; if (bodyName != null && r.name == bodyName) body = r; }
            if (nose && body)
            {
                Vector3 d = nose.bounds.center - body.bounds.center; d.y = 0;
                if (d.sqrMagnitude > 1e-8f) m.rotation = Quaternion.AngleAxis(-Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Vector3.up) * m.rotation;
            }
            holder.localScale = Vector3.one * k;
            return holder;
        }

        void AddPrey(Kind kind, string model, float size)
        {
            string nose = kind == Kind.Mouse ? "Mouse_nose" : kind == Kind.Moth ? "Moth_head" : "Tail_fork";
            string body = kind == Kind.Mouse ? "Mouse_body" : kind == Kind.Moth ? "Moth_body" : "Fish_body";
            var t = Model(model, size, nose, body); if (!t) return;
            if (kind == Kind.Fish) t.GetChild(0).rotation = Quaternion.Euler(0, 180f, 0) * t.GetChild(0).rotation;   // tail was used as the marker
            var p = new Prey { kind = kind, t = t, phase = Rnd() * 6.28f };
            if (kind == Kind.Moth)
            {
                var w = new List<Transform>();
                foreach (var c in t.GetComponentsInChildren<Transform>()) if (c.name.Contains("wing")) w.Add(c);
                p.wings = w.ToArray(); p.wp = new Vector3[w.Count]; p.wr = new Quaternion[w.Count];
                for (int i = 0; i < w.Count; i++) { p.wp[i] = w[i].localPosition; p.wr[i] = w[i].localRotation; }
            }
            prey.Add(p); if (kind != Kind.Fish) Respawn(p);
        }

        void Respawn(Prey p)
        {
            p.gone = false; p.hiding = false; p.t.gameObject.SetActive(true);
            p.home = new Vector3(Range(-130f, 130f), 0f, Range(305f, 415f));
            p.pos = p.home + (p.kind == Kind.Moth ? Vector3.up * Range(3f, 8f) : Vector3.up * .05f);
            p.heading = Rnd() * 360f; p.timer = Range(2f, 6f);
        }

        // ------------------------------------------------------------ fish shadows
        void BuildShoals()
        {
            var k = new MeshKit(); Color c = new Color(.01f, .13f, .17f, .72f);
            const int n = 14; int mid = k.V(new Vector3(0, 0, .1f), c);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                k.V(new Vector3(Mathf.Cos(a) * .32f, 0, Mathf.Sin(a) * 1.0f), c);
            }
            for (int i = 0; i < n; i++) k.Tri(mid, 1 + i, 1 + (i + 1) % n, Vector3.up);
            k.Tri(k.V(new Vector3(0, 0, -.85f), c), k.V(new Vector3(.35f, 0, -1.45f), c), k.V(new Vector3(-.35f, 0, -1.45f), c), Vector3.up);
            Mesh mesh = k.ToMesh("FishShadow");
            var mat = new Material(Shader.Find("Sprites/Default"));
            for (int s = 0; s < 7; s++)
            {
                float x = -180f + s * 60f;
                var sh = new Shoal { pos = new Vector3(x, .03f, CoastalEnvironment.ShoreZ(x) - Range(18f, 70f)), heading = Rnd() * 360f, shadows = new Transform[11], ph = new float[11] };
                sh.t = new GameObject("Shoal").transform; sh.t.SetParent(root, false);
                for (int i = 0; i < sh.shadows.Length; i++)
                {
                    var g = new GameObject("Shadow"); g.transform.SetParent(sh.t, false);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    g.transform.localPosition = new Vector3(Range(-5f, 5f), 0, Range(-6f, 6f));
                    g.transform.localScale = Vector3.one * Range(.7f, 1.5f);
                    sh.shadows[i] = g.transform; sh.ph[i] = Rnd() * 6.28f;
                }
                shoals.Add(sh);
                AddPrey(Kind.Fish, "Sea_Fish", 1.1f);
                if (prey.Count > 0 && prey[prey.Count - 1].kind == Kind.Fish) prey[prey.Count - 1].timer = 0f;
            }
        }

        static readonly string[] SwimmerNames = { "Man30", "Woman30", "Man50", "Woman50" };
        static readonly float[] SwimmerHeights = { 1.93f, 1.79f, 1.89f, 1.76f };

        // ------------------------------------------------------------ swimmers on the beach (scenery, never targets)
        void BuildWalkers()
        {
            for (int i = 0; i < 10; i++)
            {
                string who = SwimmerNames[i % SwimmerNames.Length];
                var src = Resources.Load<GameObject>("Models/D107_" + who);
                var tex = Resources.Load<Texture2D>("Models/D107_" + who + "_tex");
                if (!src) { Debug.LogError("[Tonbi] missing swimmer " + who); continue; }
                var holder = new GameObject("Swimmer").transform; holder.SetParent(root, false);
                var m = Instantiate(src, holder).transform;
                var rs = m.GetComponentsInChildren<Renderer>();
                if (tex) foreach (var r in rs) { var mt = r.material; mt.mainTexture = tex; mt.color = Color.white; if (mt.HasProperty("_Glossiness")) mt.SetFloat("_Glossiness", .08f); }
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                holder.localScale = Vector3.one * (SwimmerHeights[i % SwimmerHeights.Length] / Mathf.Max(.5f, b.size.y));
                var limbs = new List<Transform>(); var rest = new List<Quaternion>();
                foreach (var n in new[] { "LegL", "LegR", "ArmL", "ArmR" })
                    foreach (var c in m.GetComponentsInChildren<Transform>())
                        if (c.name.Contains(n)) { limbs.Add(c); rest.Add(c.localRotation); break; }
                walkers.Add(new Walker { root = holder, limbs = limbs.ToArray(), rest = rest.ToArray(), x = -160f + i * 34f + Range(-8f, 8f),
                    dir = Rnd() < .5f ? -1f : 1f, speed = Range(1.0f, 1.7f), lane = Range(4f, 13f), step = Rnd() * 6f });
            }
        }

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
                    if (p.timer <= 0f) { p.hiding = !p.hiding; p.timer = p.hiding ? Range(1f, 2.5f) : Range(2.5f, 5f); p.heading = Rnd() * 360f; p.t.gameObject.SetActive(!p.hiding); }
                    if (p.hiding) continue;
                    if (Vector3.Distance(p.pos, p.home) > 9f) p.heading = Mathf.Atan2(p.home.x - p.pos.x, p.home.z - p.pos.z) * Mathf.Rad2Deg;
                    p.pos += Quaternion.Euler(0, p.heading, 0) * Vector3.forward * 3.2f * dt;
                    p.t.position = p.pos + Vector3.up * Mathf.Abs(Mathf.Sin(now * 14f + p.phase)) * .12f;
                    p.t.rotation = Quaternion.Euler(0, p.heading, 0);
                }
                else
                {
                    p.heading += (Mathf.PerlinNoise(p.phase, now * .9f) - .5f) * 420f * dt;
                    if (Vector3.Distance(new Vector3(p.pos.x, 0, p.pos.z), p.home) > 14f) p.heading = Mathf.Atan2(p.home.x - p.pos.x, p.home.z - p.pos.z) * Mathf.Rad2Deg;
                    p.pos += Quaternion.Euler(0, p.heading, 0) * Vector3.forward * 4f * dt;
                    p.pos.y = Mathf.Clamp(p.pos.y + Mathf.Sin(now * 4.3f + p.phase) * 3f * dt, 2f, 10f);
                    p.t.position = p.pos; p.t.rotation = Quaternion.Euler(0, p.heading, 0);
                    float flap = Mathf.Sin(now * 30f + p.phase) * 48f;
                    for (int i = 0; i < p.wings.Length; i++)
                    {
                        var w = p.wings[i]; w.localPosition = p.wp[i]; w.localRotation = p.wr[i];
                        float side = w.name.Contains("-1") ? -1f : 1f;
                        w.RotateAround(p.t.position, p.t.forward, flap * side);
                    }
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
                    w.x += w.dir * w.speed * dt; w.step += dt * w.speed * 4.2f;
                    if (Mathf.Abs(w.x) > 175f) w.dir = -Mathf.Sign(w.x);
                    if (Rnd() < dt * .06f) w.pause = Range(2f, 4.5f);
                    else if (Rnd() < dt * .03f) w.dir = -w.dir;
                }
                float z = CoastalEnvironment.ShoreZ(w.x) + w.lane;
                Vector3 next = new Vector3(w.x, 0f, z), move = new Vector3(w.dir, 0f, CoastalEnvironment.ShoreZ(w.x + w.dir) - CoastalEnvironment.ShoreZ(w.x));
                w.root.position = next;
                w.root.rotation = Quaternion.Slerp(w.root.rotation, w.pause > 0f ? Quaternion.Euler(0, 180f, 0) : Quaternion.LookRotation(move), dt * 6f);
                float swing = w.pause > 0f ? 0f : Mathf.Sin(w.step) * 28f;
                for (int i = 0; i < w.limbs.Length; i++)
                {
                    var l = w.limbs[i]; l.localRotation = w.rest[i];
                    float a = (i == 0 || i == 3) ? swing : -swing;
                    if (w.pause > 0f && i == 3) l.Rotate(w.root.forward, 140f + Mathf.Sin(now * 8f) * 20f, Space.World);   // wave
                    else l.Rotate(w.root.right, a, Space.World);
                }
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
