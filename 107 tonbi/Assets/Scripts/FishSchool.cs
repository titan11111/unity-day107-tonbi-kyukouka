using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>
    /// Sea life: fish swim just under the surface and panic-leap when the kite flies low over them.
    /// Catch them with the talons - skim the water (surface fish) or snatch them mid-air (leaping fish, bonus).
    /// Everything is generated at run time, so no scene rebuild is needed.
    /// </summary>
    public class FishSchool : MonoBehaviour
    {
        public static FishSchool Instance;

        struct Sp { public string name; public int pts; public float len, speed; public int weight; public Color top, belly; }
        static readonly Sp[] Species =
        {
            new Sp { name = "イワシ", pts = 80,  len = 0.40f, speed = 5.2f, weight = 4, top = new Color(.16f, .30f, .50f), belly = new Color(.88f, .92f, .96f) },
            new Sp { name = "アジ",   pts = 120, len = 0.52f, speed = 4.4f, weight = 4, top = new Color(.20f, .40f, .44f), belly = new Color(.93f, .91f, .80f) },
            new Sp { name = "サバ",   pts = 160, len = 0.65f, speed = 4.8f, weight = 3, top = new Color(.10f, .30f, .38f), belly = new Color(.90f, .94f, .96f) },
            new Sp { name = "マダイ", pts = 320, len = 0.85f, speed = 3.6f, weight = 1, top = new Color(.88f, .30f, .30f), belly = new Color(.99f, .82f, .80f) },
        };

        class Fish
        {
            public int id, sp, state;               // state: 0 swim at the surface, 1 leaping, 2 hidden (caught / dived)
            public Transform t; public MeshFilter mf; public GameObject wake;
            public Vector3 pos, vel; public float heading, timer, panicCool, roll, rollRate;
        }
        class Splash { public Transform t; public float age = 9f, size = 1f; }

        const int Count = 16;
        const float G = 14f, WaterY = -0.03f;
        readonly List<Fish> fish = new List<Fish>();
        readonly List<Splash> splashes = new List<Splash>();
        readonly Mesh[] meshes = new Mesh[Species.Length];
        Mesh wakeMesh, ringMesh;
        Material mat, foamMat;
        Transform root;
        System.Random rng = new System.Random(1103);

        float Rnd() { return (float)rng.NextDouble(); }

        public bool Ready { get { return fish.Count > 0; } }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            root = new GameObject("Sea life").transform;
            mat = Models.Vertex; foamMat = TonbiMat.Lit(.05f);
            for (int i = 0; i < Species.Length; i++) meshes[i] = BlenderFish(Species[i].len) ?? BuildFish(Species[i]);
            wakeMesh = BuildWake(); ringMesh = BuildRing();
            for (int i = 0; i < Count; i++) fish.Add(MakeFish(i));
            for (int i = 0; i < 8; i++) splashes.Add(MakeSplash());
        }

        // ------------------------------------------------------------ meshes
        static Mesh BlenderFish(float len)
        {
            var src = Resources.Load<GameObject>("Models/D107_Fish"); if (!src) return null;
            var mf = src.GetComponentInChildren<MeshFilter>(); if (!mf || !mf.sharedMesh.isReadable) return null;
            var m = Instantiate(mf.sharedMesh); var xf = mf.transform.localToWorldMatrix;
            var vs = m.vertices; var b = new Bounds(xf.MultiplyPoint3x4(vs[0]), Vector3.zero);
            for (int i = 0; i < vs.Length; i++) { vs[i] = xf.MultiplyPoint3x4(vs[i]); b.Encapsulate(vs[i]); }
            float k = len * 1.15f / Mathf.Max(.01f, b.size.z);
            for (int i = 0; i < vs.Length; i++) vs[i] = (vs[i] - b.center) * k;
            m.vertices = vs; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static Mesh BuildFish(Sp s)
        {
            MeshKit k = new MeshKit(); float L = s.len; Color top = s.top, bel = s.belly, fin = Color.Lerp(s.top, Color.black, .25f);
            k.Loft(new Ring[] {
                new Ring(new Vector3(0, 0, .50f * L), .010f * L, .010f * L, top, bel),
                new Ring(new Vector3(0, 0, .44f * L), .050f * L, .070f * L, top, bel),
                new Ring(new Vector3(0, 0, .30f * L), .095f * L, .140f * L, top, bel),
                new Ring(new Vector3(0, 0, .10f * L), .115f * L, .170f * L, top, bel),
                new Ring(new Vector3(0, 0, -.12f * L), .100f * L, .150f * L, top, bel),
                new Ring(new Vector3(0, 0, -.30f * L), .060f * L, .085f * L, top, bel),
                new Ring(new Vector3(0, 0, -.42f * L), .028f * L, .040f * L, top, bel) }, 1, 12, Matrix4x4.identity);
            for (int sx = -1; sx <= 1; sx += 2)
                k.Ellipsoid(new Vector3(sx * .074f * L, .05f * L, .36f * L), Vector3.one * .02f * L, new Color(.03f, .03f, .04f), Matrix4x4.identity, 4, 6);
            // tail (vertical, double sided), dorsal fin
            int r0 = k.V(new Vector3(0, 0, -.40f * L), fin), up = k.V(new Vector3(0, .21f * L, -.66f * L), fin);
            int nt = k.V(new Vector3(0, 0, -.55f * L), fin), lo = k.V(new Vector3(0, -.21f * L, -.66f * L), fin);
            k.Tri(r0, up, nt, Vector3.right); k.Tri(r0, up, nt, Vector3.left); k.Tri(r0, nt, lo, Vector3.right); k.Tri(r0, nt, lo, Vector3.left);
            int d0 = k.V(new Vector3(0, .165f * L, .12f * L), fin), d1 = k.V(new Vector3(0, .150f * L, -.12f * L), fin), d2 = k.V(new Vector3(0, .31f * L, -.10f * L), fin);
            k.Tri(d0, d1, d2, Vector3.right); k.Tri(d0, d1, d2, Vector3.left);
            return k.ToMesh("Fish_" + s.name);
        }

        static Mesh BuildWake()
        {
            MeshKit k = new MeshKit(); Color c = new Color(.95f, .98f, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new Vector3(s * .10f, .08f, -.30f), b = new Vector3(s * .95f, .08f, -2.7f);
                Vector3 d = (b - a).normalized, n = new Vector3(d.z, 0f, -d.x) * .17f;
                k.Flat(a - n, a + n, b + n, b - n, c, Vector3.up);
            }
            k.Flat(new Vector3(-.09f, .075f, -.30f), new Vector3(.09f, .075f, -.30f), new Vector3(.04f, .075f, -1.8f), new Vector3(-.04f, .075f, -1.8f), new Color(.85f, .95f, 1f), Vector3.up);
            return k.ToMesh("FishWake");
        }

        static Mesh BuildRing()
        {
            MeshKit k = new MeshKit(); int n = 28; int[] o = new int[n], inn = new int[n];
            for (int i = 0; i < n; i++)
            {
                float th = i * Mathf.PI * 2f / n; Vector3 d = new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th));
                o[i] = k.V(d + Vector3.up * .07f, Color.white); inn[i] = k.V(d * .74f + Vector3.up * .07f, Color.white);
            }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; k.Quad(inn[i], o[i], o[j], inn[j], Vector3.up); }
            return k.ToMesh("SplashRing");
        }

        // ------------------------------------------------------------ spawning
        int PickSpecies()
        {
            int total = 0; foreach (var s in Species) total += s.weight;
            int r = rng.Next(total);
            for (int i = 0; i < Species.Length; i++) { r -= Species[i].weight; if (r < 0) return i; }
            return 0;
        }

        Fish MakeFish(int id)
        {
            var f = new Fish { id = id };
            var go = new GameObject("Fish"); go.transform.SetParent(root, false);
            f.mf = go.AddComponent<MeshFilter>(); go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            f.t = go.transform;
            var wk = new GameObject("Wake"); wk.transform.SetParent(go.transform, false);
            wk.AddComponent<MeshFilter>().sharedMesh = wakeMesh; wk.AddComponent<MeshRenderer>().sharedMaterial = foamMat;
            f.wake = wk;
            Respawn(f, true);
            return f;
        }

        Splash MakeSplash()
        {
            var s = new Splash();
            var go = new GameObject("Splash"); go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = ringMesh; go.AddComponent<MeshRenderer>().sharedMaterial = foamMat;
            s.t = go.transform; go.SetActive(false);
            return s;
        }

        void Respawn(Fish f, bool initial)
        {
            f.sp = PickSpecies(); f.mf.sharedMesh = meshes[f.sp];
            f.wake.transform.localScale = Vector3.one * Species[f.sp].len;
            float x = (Rnd() * 2f - 1f) * 210f;
            f.pos = new Vector3(x, WaterY, CoastalEnvironment.ShoreZ(x) - (10f + Rnd() * 85f));
            f.heading = Rnd() * 360f; f.state = 0; f.vel = Vector3.zero;
            f.timer = initial ? 1f + Rnd() * 6f : 2.5f + Rnd() * 5f; f.panicCool = 0f;
            f.t.gameObject.SetActive(true); f.wake.SetActive(true);
            f.t.position = f.pos; f.t.rotation = Quaternion.Euler(0, f.heading, 0);
        }

        public void ResetAll()
        {
            if (fish.Count == 0) return;
            foreach (var f in fish) Respawn(f, true);
            foreach (var s in splashes) { s.age = 9f; s.t.gameObject.SetActive(false); }
        }

        public void Splashed(Vector3 p, float size)
        {
            Splash best = splashes[0];
            foreach (var s in splashes) if (s.age > best.age) best = s;
            best.age = 0f; best.size = size; SplashDrops.Burst(p, size);
            best.t.position = new Vector3(p.x, 0f, p.z); best.t.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------ simulation
        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.bird == null || fish.Count == 0) return;
            float dt = Mathf.Min(gm.SimDt > 0f ? gm.SimDt : Time.deltaTime, 0.05f);
            var bird = gm.bird; Vector3 bp = bird.transform.position;
            bool scare = gm.playing && !bird.Standing && bp.y < 24f;
            bool canCatch = gm.playing && !bird.Standing && bp.y < 24f && bird.diving;   // same rule as every animal: dive to catch
            Vector3 t0 = bird.prevPos + Vector3.down * 1.1f, t1 = bp + Vector3.down * 1.1f;

            foreach (var f in fish)
            {
                StepFish(f, dt, bp, scare);
                if (!canCatch || f.state == 2) continue;
                bool air = f.state == 1;
                Vector3 fp = f.pos + (air ? Vector3.zero : Vector3.up * .1f);
                if (SegDist(t0, t1, fp) < 2.9f + Species[f.sp].len * .3f)
                {
                    var s = Species[f.sp];
                    gm.CatchFish(s.name, s.pts, Color.Lerp(s.top, s.belly, .45f), air, f.pos);
                    if (!air) Splashed(f.pos, .6f);
                    f.state = 2; f.timer = 4f + Rnd() * 4f; f.t.gameObject.SetActive(false);
                }
            }

            foreach (var s in splashes)
            {
                if (s.age >= 1f) { if (s.t.gameObject.activeSelf) s.t.gameObject.SetActive(false); continue; }
                s.age += dt * 1.25f;
                float e = Mathf.Clamp01(s.age);
                s.t.localScale = Vector3.one * Mathf.Lerp(.5f, 2.6f, 1f - (1f - e) * (1f - e)) * s.size;
            }
        }

        void StepFish(Fish f, float dt, Vector3 bp, bool scare)
        {
            if (f.state == 2)
            {
                f.timer -= dt; if (f.timer <= 0f) Respawn(f, false);
                return;
            }
            var sp = Species[f.sp];
            f.panicCool = Mathf.Max(0f, f.panicCool - dt);
            if (f.state == 1)
            {
                f.vel.y -= G * dt; f.pos += f.vel * dt;
                f.roll += f.rollRate * dt;
                Vector3 vf = f.vel.sqrMagnitude > .01f ? f.vel.normalized : Vector3.forward;
                f.t.position = f.pos; f.t.rotation = Quaternion.LookRotation(vf) * Quaternion.Euler(0f, 0f, f.roll);
                if (f.pos.y <= WaterY && f.vel.y < 0f)
                {
                    f.pos.y = WaterY; f.heading = Mathf.Atan2(f.vel.x, f.vel.z) * Mathf.Rad2Deg; f.state = 0;
                    f.timer = 3.5f + Rnd() * 6f; f.panicCool = 2.5f; f.wake.SetActive(true);
                    Splashed(f.pos, sp.len * 1.1f);
                    if (Rnd() < .3f) { f.state = 2; f.timer = 1.5f + Rnd() * 2f; f.t.gameObject.SetActive(false); }   // dives away
                }
                return;
            }

            // --- swimming at the surface
            Vector3 p = f.pos;
            float shore = CoastalEnvironment.ShoreZ(p.x), depth = shore - p.z;
            float h = f.heading + (Mathf.PerlinNoise(f.id * 7.1f, Time.time * .35f) - .5f) * 150f * dt;
            if (depth < 7f || depth > 105f || Mathf.Abs(p.x) > 225f)
            {
                float hx = Mathf.Clamp(p.x, -200f, 200f) * .6f, hz = CoastalEnvironment.ShoreZ(hx) - 45f;
                h = Mathf.MoveTowardsAngle(h, Mathf.Atan2(hx - p.x, hz - p.z) * Mathf.Rad2Deg, 110f * dt);
            }
            f.heading = h;
            float dx = bp.x - p.x, dz = bp.z - p.z, near = Mathf.Sqrt(dx * dx + dz * dz);
            bool panic = scare && near < 45f;
            if (panic && f.panicCool <= 0f && f.timer > .7f) { f.timer = .15f + Rnd() * .45f; f.panicCool = 3f; }   // startled: leap soon
            float speed = sp.speed * (panic ? 1.8f : 1f);
            Vector3 dir = new Vector3(Mathf.Sin(h * Mathf.Deg2Rad), 0f, Mathf.Cos(h * Mathf.Deg2Rad));
            p += dir * speed * dt; p.y = WaterY + Mathf.Sin(Time.time * 5f + f.id) * .03f;
            f.pos = p;
            f.t.position = p; f.t.rotation = Quaternion.Euler(0f, h + 7f * Mathf.Sin(Time.time * 13f + f.id * 1.7f), 0f);

            f.timer -= dt;
            if (f.timer <= 0f)
            {
                float up = 8.5f + Rnd() * 4f, fw = 3f + Rnd() * 3.5f;
                f.vel = dir * fw + Vector3.up * up; f.state = 1; f.wake.SetActive(false);
                f.roll = 0f; f.rollRate = (Rnd() < .5f ? -1f : 1f) * (60f + Rnd() * 160f);
                Splashed(p, sp.len * 1.2f);
            }
        }

        // ------------------------------------------------------------ queries
        /// <summary>Nearest visible fish within 150 m of from (for the HUD marker).</summary>
        public void Targets(List<KeyValuePair<Vector3, string>> list)
        {
            foreach (var f in fish) if (f.state != 2) list.Add(new KeyValuePair<Vector3, string>(f.pos, "Fish"));
        }

        public bool Nearest(Vector3 from, out Vector3 pos, out string label, out float dist)
        {
            pos = Vector3.zero; label = ""; dist = 1e9f; bool found = false;
            foreach (var f in fish)
            {
                if (f.state == 2) continue;
                float d = Vector3.Distance(from, f.pos);
                if (d < dist && d < 150f) { dist = d; pos = f.pos; label = Species[f.sp].name; found = true; }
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
