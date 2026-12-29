using UnityEngine;
namespace Tonbi
{
    // Geometry helpers only. v2 GameManager, flight, threats and weather remain authoritative.
    public static class CoastalEnvironment
    {
        static Material Lit => TonbiMat.Lit(.18f);
        static Color RandCol(System.Random r, float saturation, float value) => Color.HSVToRGB((float)r.NextDouble(), saturation, value);
        public static void Build(Transform world)
        {
            var rng = new System.Random(20261103);
            BuildGround(world); BuildBeachProps(world, rng); BuildTown(world, rng);
            BuildTrees(world, rng); BuildScenery(world); CoastalLife.Build(world);
            foreach (var xz in new[] { new Vector2(125,70), new Vector2(35,118), new Vector2(-62,52), new Vector2(-132,104), new Vector2(70,18) })
            {
                var go = new GameObject("Thermal"); go.transform.SetParent(world, false);
                go.transform.position = new Vector3(xz.x,0,xz.y); go.AddComponent<Thermal>();
            }
        }
        public static float ShoreZ(float x)
        {
            return -(23f + 13f * Mathf.Sin(0.011f * x + 0.6f) + 6f * Mathf.Sin(0.0045f * x + 2.2f) + 2.5f * Mathf.Sin(0.029f * x + 4f) + 1.5f * Mathf.Sin(0.09f * x + 1f));
        }

        static GameObject FlatGrid(string name, Transform parent, Material mat, Mesh m)
        {
            GameObject g = new GameObject(name); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        static void BuildSandStrip(Transform world)
        {
            int nx = 401; float x0 = -2000f, dx = 10f; float zBack = 500f;
            Vector3[] v = new Vector3[nx * 2]; Vector3[] n = new Vector3[nx * 2]; Vector2[] uv = new Vector2[nx * 2];
            for (int i = 0; i < nx; i++)
            {
                float x = x0 + dx * i;
                v[i * 2] = new Vector3(x, 0f, ShoreZ(x)); v[i * 2 + 1] = new Vector3(x, 0f, zBack);
                n[i * 2] = Vector3.up; n[i * 2 + 1] = Vector3.up; uv[i * 2] = new Vector2(x, v[i * 2].z); uv[i * 2 + 1] = new Vector2(x, zBack);
            }
            int[] t = new int[(nx - 1) * 6];
            for (int i = 0; i < nx - 1; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, o = i * 6;
                t[o] = a; t[o + 1] = b; t[o + 2] = c; t[o + 3] = c; t[o + 4] = b; t[o + 5] = d;   // winding: faces +Y
            }
            Mesh m = new Mesh(); m.name = "SandStrip"; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            m.vertices = v; m.normals = n; m.uv = uv; m.triangles = t; m.RecalculateBounds();
            FlatGrid("Sand", world, TonbiMat.Sand(), m);
        }

        static Mesh GridMesh(int nu, int nv, System.Func<int, int, Vector3> pos, System.Func<int, int, Color> col, bool wrapU)
        {
            Vector3[] v = new Vector3[nu * nv]; Color[] c = new Color[nu * nv];
            for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { v[j * nu + i] = pos(i, j); c[j * nu + i] = col(i, j); }
            int cu = wrapU ? nu : nu - 1;
            int[] t = new int[cu * (nv - 1) * 6]; int k = 0;
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < cu; i++)
                {
                    int i2 = (i + 1) % nu;
                    int a = j * nu + i, b = j * nu + i2, cc = (j + 1) * nu + i, d = (j + 1) * nu + i2;
                    t[k++] = a; t[k++] = cc; t[k++] = b; t[k++] = b; t[k++] = cc; t[k++] = d;
                }
            Mesh m = new Mesh(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = v; m.colors = c; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static void BuildMountains(Transform world)
        {
            Material mm = TonbiMat.Mountain();
            Color forest = new Color(.26f, .36f, .34f), rock = new Color(.40f, .36f, .42f), snow = new Color(.97f, .97f, 1f), snowSh = new Color(.80f, .83f, .93f);

            // --- Mt. Fuji: concave skirt, jagged snow line, base well beyond the town
            Vector3 fp = new Vector3(650f, -0.3f, 2300f); float R = 1700f, H = 640f, topR = 60f;
            int nu = 96, nv = 40;
            System.Func<int, int, Vector3> fpos = (i, j) =>
            {
                float tt = j / (float)(nv - 1), ang = i * Mathf.PI * 2f / nu;
                float r = Mathf.Lerp(topR, R, Mathf.Pow(1f - tt, 1.6f));
                r *= 1f + 0.035f * Mathf.Sin(ang * 7f + tt * 3f) * tt * (1f - tt) * 4f + 0.02f * Mathf.Sin(ang * 13f + 1f) * tt * (1f - tt) * 4f;
                float y = H * Mathf.Pow(tt, 1.0f) + 14f * Mathf.Sin(ang * 9f + tt * 11f) * tt * (1f - tt);
                if (j == nv - 1) y = H - 30f * (1f - Mathf.Clamp01(0f));                           // crater rim a bit lower than the shoulder
                return new Vector3(fp.x + Mathf.Cos(ang) * r, fp.y + y, fp.z + Mathf.Sin(ang) * r * 0.92f);
            };
            System.Func<int, int, Color> fcol = (i, j) =>
            {
                float tt = j / (float)(nv - 1), ang = i * Mathf.PI * 2f / nu;
                float line = 0.66f + 0.06f * Mathf.Sin(ang * 9f) + 0.04f * Mathf.Sin(ang * 17f + 2f) + 0.025f * Mathf.Sin(ang * 31f + 4f);
                Color body = Color.Lerp(forest, rock, Mathf.SmoothStep(0.15f, 0.62f, tt));
                float sn = Mathf.SmoothStep(line - 0.03f, line + 0.05f, tt);
                Color sc = Color.Lerp(snowSh, snow, 0.5f + 0.5f * Mathf.Sin(ang * 5f + tt * 20f));
                return Color.Lerp(body, sc, sn);
            };
            FlatGrid("Fuji", world, mm, GridMesh(nu, nv, fpos, fcol, true));

            // --- layered ridges in front of it (fade bluer with distance)
            float[] z0 = { 1050f, 1500f, 1900f }; float[] amp = { 90f, 170f, 260f };
            Color[] rc = { new Color(.30f, .40f, .36f), new Color(.32f, .42f, .46f), new Color(.34f, .44f, .54f) };
            for (int r = 0; r < 3; r++)
            {
                int rx = 177, rz = 12; float xa = -3500f, dxr = 40f, depth = 520f; float zz = z0[r], aa = amp[r]; Color cc = rc[r]; int sd = r * 37;
                System.Func<int, int, Vector3> rpos = (i, j) =>
                {
                    float x = xa + dxr * i, s = j / (float)(rz - 1);
                    float a = aa * (0.55f + 0.25f * Mathf.Sin(x * 0.0021f + sd) + 0.14f * Mathf.Sin(x * 0.0063f + sd * 2f) + 0.06f * Mathf.Sin(x * 0.019f + sd * 3f));
                    float prof = Mathf.Pow(Mathf.Sin(s * Mathf.PI), 1.2f);
                    return new Vector3(x, -0.4f + a * prof, zz + s * depth);
                };
                System.Func<int, int, Color> rcol = (i, j) =>
                {
                    float s = j / (float)(rz - 1); float topK = Mathf.Sin(s * Mathf.PI);
                    return Color.Lerp(cc * 0.85f, cc * 1.18f, topK);
                };
                FlatGrid("Ridge" + r, world, mm, GridMesh(rx, rz, rpos, rcol, false));
            }

            // --- lowland between the beach town and the mountains
            Color lc = new Color(.42f, .52f, .42f);
            FlatGrid("Lowland", world, mm, GridMesh(2, 2,
                (i, j) => new Vector3(i == 0 ? -4000f : 4000f, -0.6f, j == 0 ? 480f : 4800f),
                (i, j) => lc, false));
        }

        static void BuildGround(Transform world)
        {
            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Plane); sea.name = "Sea"; if (Application.isPlaying) Object.Destroy(sea.GetComponent<Collider>()); else Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(world, false); sea.transform.position = new Vector3(0f, -0.05f, -1495f); sea.transform.localScale = new Vector3(400f, 1f, 301f);
            sea.GetComponent<MeshRenderer>().sharedMaterial = TonbiMat.Sea();
            BuildSandStrip(world);

            // promenade + sea wall + road with lane markings
            MeshKit k = new MeshKit();
            Color asphalt = new Color(.30f, .31f, .33f);
            k.Box(new Vector3(0f, 0.05f, 186f), new Vector3(2000f, 0.1f, 40f), asphalt, Matrix4x4.identity);
            k.Box(new Vector3(0f, 0.04f, 155f), new Vector3(2000f, 0.08f, 10f), new Color(.72f, .68f, .6f), Matrix4x4.identity);
            k.Box(new Vector3(0f, 0.55f, 150.3f), new Vector3(2000f, 1.1f, 1.2f), new Color(.78f, .76f, .72f), Matrix4x4.identity);
            for (float x = -950f; x < 950f; x += 14f) k.Box(new Vector3(x, 0.11f, 186f), new Vector3(6f, 0.02f, 0.5f), new Color(.95f, .95f, .85f), Matrix4x4.identity);
            MeshKit.Make("Road", world, k, TonbiMat.Lit(0.1f));
        }

        static void BuildBeachProps(Transform world, System.Random rng)
        {
            MeshKit k = new MeshKit();
            Material lit = Lit;
            // striped parasols + towels
            for (int i = 0; i < 34; i++)
            {
                float x = (float)(rng.NextDouble() * 380 - 190), z = (float)(22 + rng.NextDouble() * 118);
                Color c1 = RandCol(rng, .75f, 1f); Color c2 = Color.white;
                k.Loft(new Ring[] { new Ring(new Vector3(x, 0f, z), .08f, .08f, Color.white), new Ring(new Vector3(x, 3.3f, z), .07f, .07f, Color.white) }, 0, 6, Matrix4x4.identity);
                int wedges = 8;
                for (int w = 0; w < wedges; w++)
                {
                    float a0 = Mathf.PI * 2f * w / wedges, a1 = Mathf.PI * 2f * (w + 1) / wedges;
                    Color c = (w % 2 == 0) ? c1 : c2;
                    Vector3 apex = new Vector3(x, 4.0f, z);
                    Vector3 p0 = new Vector3(x + Mathf.Cos(a0) * 2.7f, 3.2f, z + Mathf.Sin(a0) * 2.7f);
                    Vector3 p1 = new Vector3(x + Mathf.Cos(a1) * 2.7f, 3.2f, z + Mathf.Sin(a1) * 2.7f);
                    int ia = k.V(apex, c), ib = k.V(p0, c), ic = k.V(p1, c);
                    k.Tri(ia, ib, ic, Vector3.up);
                    int ja = k.V(apex - Vector3.up * 0.05f, Color.Lerp(c, Color.black, .25f)), jb = k.V(p0 - Vector3.up * 0.05f, Color.Lerp(c, Color.black, .25f)), jc = k.V(p1 - Vector3.up * 0.05f, Color.Lerp(c, Color.black, .25f));
                    k.Tri(ja, jb, jc, Vector3.down);
                }
                // towel
                float tx = x + (float)(rng.NextDouble() * 6 - 3), tz = z + (float)(rng.NextDouble() * 4 + 2);
                Color t1 = RandCol(rng, .6f, 1f);
                for (int s = 0; s < 5; s++)
                {
                    Color tc = (s % 2 == 0) ? t1 : Color.white;
                    k.Flat(new Vector3(tx - 1.0f + s * 0.4f, 0.04f, tz - 1.8f), new Vector3(tx - 0.6f + s * 0.4f, 0.04f, tz - 1.8f), new Vector3(tx - 0.6f + s * 0.4f, 0.04f, tz + 1.8f), new Vector3(tx - 1.0f + s * 0.4f, 0.04f, tz + 1.8f), tc, Vector3.up);
                }
            }
            // surfboards stuck upright in the sand
            for (int i = 0; i < 9; i++)
            {
                float x = (float)(rng.NextDouble() * 360 - 180), z = (float)(16 + rng.NextDouble() * 20);
                Color bc = RandCol(rng, .7f, 1f);
                Matrix4x4 xf = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(8f, (float)rng.NextDouble() * 360f, 0f), Vector3.one);
                k.Loft(new Ring[] { new Ring(new Vector3(0f, 0f, 0f), .02f, .01f, bc), new Ring(new Vector3(0f, .3f, 0f), .28f, .03f, bc), new Ring(new Vector3(0f, 1.6f, 0f), .30f, .03f, Color.Lerp(bc, Color.white, .6f)),
                    new Ring(new Vector3(0f, 2.6f, 0f), .22f, .025f, bc), new Ring(new Vector3(0f, 3.1f, 0f), .02f, .01f, bc) }, 0, 8, xf);
            }
            // beach balls
            for (int i = 0; i < 8; i++)
            {
                float x = (float)(rng.NextDouble() * 360 - 180), z = (float)(14 + rng.NextDouble() * 120);
                Color a = RandCol(rng, .8f, 1f);
                k.Ellipsoid(new Vector3(x, 0.5f, z), new Vector3(.5f, .5f, .5f), a, Matrix4x4.identity, 6, 10);
                k.Ellipsoid(new Vector3(x, 0.5f, z) + new Vector3(0f, 0.42f, 0f), new Vector3(.2f, .12f, .2f), Color.white, Matrix4x4.identity, 3, 8);
            }
            // sandcastles
            for (int i = 0; i < 5; i++)
            {
                float x = (float)(rng.NextDouble() * 300 - 150), z = (float)(20 + rng.NextDouble() * 60);
                Color sc = new Color(.82f, .72f, .52f);
                k.Loft(new Ring[] { new Ring(new Vector3(x, 0f, z), 1.4f, 1.4f, sc), new Ring(new Vector3(x, 0.9f, z), 1.2f, 1.2f, sc), new Ring(new Vector3(x, 1.0f, z), 0.9f, 0.9f, sc), new Ring(new Vector3(x, 1.6f, z), .8f, .8f, sc), new Ring(new Vector3(x, 2.6f, z), .05f, .05f, new Color(.95f, .4f, .4f)) }, 0, 10, Matrix4x4.identity);
                for (int t = 0; t < 4; t++)
                {
                    float a = t * Mathf.PI * 0.5f + 0.78f;
                    Vector3 tp = new Vector3(x + Mathf.Cos(a) * 1.6f, 0f, z + Mathf.Sin(a) * 1.6f);
                    k.Loft(new Ring[] { new Ring(tp, .45f, .45f, sc), new Ring(tp + Vector3.up * 1.0f, .4f, .4f, sc), new Ring(tp + Vector3.up * 1.6f, .03f, .03f, sc) }, 0, 8, Matrix4x4.identity);
                }
            }
            // rocks, shells and driftwood
            for (int i = 0; i < 40; i++)
            {
                float x = (float)(rng.NextDouble() * 380 - 190), z = (float)(2 + rng.NextDouble() * 150);
                float s = i < 14 ? (float)(0.5 + rng.NextDouble() * 1.6) : 0.18f;
                Color rc = i < 14 ? new Color(.42f, .40f, .38f) : new Color(.95f, .85f, .8f);
                k.Ellipsoid(new Vector3(x, s * 0.35f, z), new Vector3(s, s * 0.6f, s * 0.8f), rc, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one), 4, 8);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = (float)(rng.NextDouble() * 360 - 180), z = (float)(6 + rng.NextDouble() * 30);
                Matrix4x4 xf = Matrix4x4.TRS(new Vector3(x, 0.3f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 90f), Vector3.one);
                k.Loft(new Ring[] { new Ring(new Vector3(0f, 0f, 0f), .1f, .1f, new Color(.35f, .27f, .2f)), new Ring(new Vector3(0f, 1.2f, 0f), .14f, .12f, new Color(.4f, .32f, .25f)), new Ring(new Vector3(0f, 2.6f, 0f), .06f, .06f, new Color(.33f, .26f, .2f)) }, 0, 6, xf);
            }
            // lifeguard flag poles
            for (int i = 0; i < 3; i++)
            {
                float x = -60f + i * 70f, z = 24f;
                k.Loft(new Ring[] { new Ring(new Vector3(x, 0f, z), .06f, .06f, Color.white), new Ring(new Vector3(x, 4.5f, z), .05f, .05f, Color.white) }, 0, 5, Matrix4x4.identity);
                k.Flat(new Vector3(x, 4.5f, z), new Vector3(x + 1.6f, 4.3f, z), new Vector3(x + 1.6f, 3.4f, z), new Vector3(x, 3.5f, z), i == 1 ? new Color(.9f, .15f, .1f) : new Color(.95f, .8f, .1f), Vector3.back);
                k.Flat(new Vector3(x, 4.5f, z), new Vector3(x + 1.6f, 4.3f, z), new Vector3(x + 1.6f, 3.4f, z), new Vector3(x, 3.5f, z), i == 1 ? new Color(.9f, .15f, .1f) : new Color(.95f, .8f, .1f), Vector3.forward);
            }
            MeshKit.Make("BeachProps", world, k, lit);

            // lifeguard tower (collider proxy + visual)
            GameObject proxy = new GameObject("LifeguardTower");
            proxy.transform.SetParent(world, false); proxy.transform.position = new Vector3(40f, 3.35f, 40f); proxy.transform.localScale = new Vector3(4.8f, 6.7f, 4.8f);
            proxy.AddComponent<BuildingObstacle>().parapet = .225f;   // the red roof slab is only 0.25 m thick
            MeshKit tk = new MeshKit();
            Color wood = new Color(.9f, .88f, .8f), red = new Color(.85f, .15f, .12f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
                tk.Box(new Vector3(40f + sx * 2.0f, 2.0f, 40f + sz * 2.0f), new Vector3(.3f, 4.0f, .3f), wood, Matrix4x4.identity);
            tk.Box(new Vector3(40f, 4.2f, 40f), new Vector3(4.8f, .3f, 4.8f), wood, Matrix4x4.identity);
            tk.Box(new Vector3(40f, 5.3f, 40f), new Vector3(4.2f, 1.9f, 4.2f), wood, Matrix4x4.identity);
            tk.Box(new Vector3(40f, 5.4f, 42.12f), new Vector3(3.4f, 1.0f, .06f), new Color(.2f, .35f, .45f), Matrix4x4.identity);
            tk.Box(new Vector3(40f, 6.8f, 40f), new Vector3(5.2f, .25f, 5.2f), red, Matrix4x4.identity);
            tk.Box(new Vector3(40f, 3.2f, 42.6f), new Vector3(.3f, 2.2f, 2.4f), wood, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one));
            MeshKit.Make("LifeguardVisual", world, tk, lit);
        }

        static void MakeBuilding(Transform world, System.Random rng, Vector3 groundPos, Vector3 size, Color wall, bool hotel)
        {
            GameObject proxy = new GameObject(hotel ? "Hotel" : "Building");
            proxy.transform.SetParent(world, false);
            proxy.transform.position = groundPos + Vector3.up * (size.y * 0.5f);
            proxy.transform.localScale = size;
            proxy.AddComponent<BuildingObstacle>();

            MeshKit k = new MeshKit();
            Vector3 c = proxy.transform.position;
            k.Box(c, size, wall, Matrix4x4.identity);
            k.Box(c + new Vector3(0f, size.y * 0.5f + 0.4f, 0f), new Vector3(size.x + 0.6f, 0.8f, size.z + 0.6f), Color.Lerp(wall, Color.gray, .4f), Matrix4x4.identity);   // parapet
            // windows on the sea-facing (-Z) side and the two long sides
            float floorH = 3.2f; int floors = Mathf.Max(2, Mathf.FloorToInt((size.y - 3f) / floorH));
            int cols = Mathf.Max(2, Mathf.FloorToInt(size.x / 3.5f));
            Color glass = new Color(.18f, .30f, .42f);
            for (int f = 0; f < floors; f++)
                for (int cI = 0; cI < cols; cI++)
                {
                    float wx = c.x - size.x * 0.5f + (cI + 0.5f) * size.x / cols;
                    float wy = groundPos.y + 3f + f * floorH;
                    k.Box(new Vector3(wx, wy, c.z - size.z * 0.5f - 0.03f), new Vector3(1.6f, 1.7f, 0.08f), glass, Matrix4x4.identity);
                    if (hotel) k.Box(new Vector3(wx, wy - 0.95f, c.z - size.z * 0.5f - 0.35f), new Vector3(2.4f, 0.12f, 0.7f), new Color(.9f, .9f, .88f), Matrix4x4.identity); // balcony
                }
            // rooftop clutter (AC units / water tank)
            k.Box(c + new Vector3(size.x * 0.25f, size.y * 0.5f + 1.1f, size.z * 0.2f), new Vector3(2.2f, 1.2f, 1.6f), new Color(.7f, .72f, .74f), Matrix4x4.identity);
            if (hotel) k.Loft(new Ring[] { new Ring(c + new Vector3(-size.x * 0.25f, size.y * 0.5f + 0.8f, 0f), 1.4f, 1.4f, new Color(.55f, .6f, .65f)), new Ring(c + new Vector3(-size.x * 0.25f, size.y * 0.5f + 3.2f, 0f), 1.4f, 1.4f, new Color(.55f, .6f, .65f)) }, 0, 10, Matrix4x4.identity);
            MeshKit.Make("Visual", world, k, Lit);

            // night glow windows (unlit, driven by global _TonbiGlow)
            MeshKit gk = new MeshKit();
            for (int f = 0; f < floors; f++)
                for (int cI = 0; cI < cols; cI++)
                {
                    if (rng.NextDouble() < 0.35) continue;
                    float wx = c.x - size.x * 0.5f + (cI + 0.5f) * size.x / cols;
                    float wy = groundPos.y + 3f + f * floorH;
                    gk.Box(new Vector3(wx, wy, c.z - size.z * 0.5f - 0.09f), new Vector3(1.3f, 1.3f, 0.04f), new Color(1f, .85f, .5f), Matrix4x4.identity);
                }
            MeshKit.Make("Glow", world, gk, TonbiMat.Unlit());
        }

        static void BuildTown(Transform world, System.Random rng)
        {
            for (int i = 0; i < 40; i++)
            {
                Vector3 size = new Vector3((float)(20 + rng.NextDouble() * 20), (float)(12 + rng.NextDouble() * 28), (float)(14 + rng.NextDouble() * 12));
                Vector3 gp = new Vector3((float)(rng.NextDouble() * 1040 - 520), 0f, (float)(214 + rng.NextDouble() * 56));
                MakeBuilding(world, rng, gp, size, Color.HSVToRGB((float)rng.NextDouble(), .12f, .95f), false);
            }
            for (int i = 0; i < 9; i++)
            {
                float h = (float)(22 + rng.NextDouble() * 36);
                Vector3 size = new Vector3((float)(24 + rng.NextDouble() * 10), h, (float)(16 + rng.NextDouble() * 6));
                Vector3 gp = new Vector3(-300f + i * 75f + (float)(rng.NextDouble() * 24 - 12), 0f, (float)(198 + rng.NextDouble() * 14));
                MakeBuilding(world, rng, gp, size, Color.HSVToRGB((float)rng.NextDouble(), .08f, .93f), true);
            }
        }

        static void BuildTrees(Transform world, System.Random rng)
        {
            Material lit = Lit;
            Color trunkC = new Color(.35f, .24f, .15f), pineC = new Color(.14f, .36f, .20f), palmT = new Color(.52f, .40f, .27f), frond = new Color(.20f, .52f, .24f);
            for (float x = -340f; x <= 340f; x += 15f)
            {
                GameObject t = new GameObject("Pine"); t.transform.SetParent(world, false);
                t.transform.position = new Vector3(x + (float)(rng.NextDouble() * 8 - 4), 0f, 156f + (float)(rng.NextDouble() * 5 - 2));
                MeshKit k = new MeshKit();
                k.Loft(new Ring[] { new Ring(new Vector3(0f, 0f, 0f), .6f, .6f, trunkC), new Ring(new Vector3(0f, 6f, 0f), .35f, .35f, trunkC) }, 0, 8, Matrix4x4.identity);
                for (int l = 0; l < 4; l++)
                {
                    float y = 4f + l * 2.6f, r = 4.2f - l * 0.8f;
                    k.Loft(new Ring[] { new Ring(new Vector3(0f, y, 0f), r, r, Color.Lerp(pineC, Color.black, .15f)), new Ring(new Vector3(0f, y + 2.4f, 0f), 0.15f, 0.15f, pineC) }, 0, 10, Matrix4x4.identity);
                }
                MeshKit.Make("Mesh", t.transform, k, lit);
                TreeObstacle to = t.AddComponent<TreeObstacle>(); to.r = 3.4f; to.h = 13f;
            }
            for (float x = -330f; x <= 330f; x += 38f)
            {
                GameObject t = new GameObject("Palm"); t.transform.SetParent(world, false);
                t.transform.position = new Vector3(x + (float)(rng.NextDouble() * 12 - 6), 0f, 166f + (float)(rng.NextDouble() * 4 - 2));
                MeshKit k = new MeshKit();
                float lean = (float)(rng.NextDouble() * 1.6 - 0.8);
                Ring[] trunk = new Ring[6];
                for (int i = 0; i < 6; i++) { float h = i * 1.7f; trunk[i] = new Ring(new Vector3(lean * (h / 8.5f) * (h / 8.5f) * 2f, h, 0f), .5f - i * .04f, .5f - i * .04f, palmT); }
                k.Loft(trunk, 0, 8, Matrix4x4.identity);
                Vector3 top = trunk[5].c;
                for (int f = 0; f < 8; f++)
                {
                    float a = f * Mathf.PI * 2f / 8f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                    int nu = 5;
                    int[] l1 = new int[nu + 1], l2 = new int[nu + 1];
                    for (int u = 0; u <= nu; u++)
                    {
                        float uu = u / (float)nu; float wd = 0.9f * Mathf.Sin(uu * Mathf.PI * 0.9f + 0.15f);
                        Vector3 p = top + dir * (uu * 4.2f) + Vector3.up * (1.2f * Mathf.Sin(uu * Mathf.PI * 0.6f) - uu * uu * 1.6f);
                        l1[u] = k.V(p + side * wd, frond); l2[u] = k.V(p - side * wd, Color.Lerp(frond, Color.black, .2f));
                    }
                    for (int u = 0; u < nu; u++) { k.Quad(l1[u], l1[u + 1], l2[u + 1], l2[u], Vector3.up); k.Quad(l1[u], l1[u + 1], l2[u + 1], l2[u], Vector3.down); }
                }
                MeshKit.Make("Mesh", t.transform, k, lit);
                TreeObstacle to = t.AddComponent<TreeObstacle>(); to.r = 3f; to.h = 10f;
            }
        }

        static void BuildScenery(Transform world)
        {
            IslandBuilder.Build(world);
            var k=new MeshKit(); Color white=new Color(.86f,.88f,.84f),glass=new Color(.19f,.31f,.34f);
            k.Loft(new[]{new Ring(new Vector3(-420,54,-330),2.4f,2.4f,white),new Ring(new Vector3(-420,90,-330),1.2f,1.2f,white),new Ring(new Vector3(-420,90.1f,-330),5,5,white),new Ring(new Vector3(-420,96,-330),4.2f,4.2f,glass),new Ring(new Vector3(-420,97,-330),5.2f,5.2f,white)},0,16,Matrix4x4.identity);
            k.Box(new Vector3(-430,2,-139),new Vector3(5.5f,1.1f,280),new Color(.65f,.62f,.54f),Matrix4x4.identity);
            MeshKit.Make("Enoshima Sea Candle and causeway",world,k,Lit);
            BuildMountains(world);
        }
    }
}
