using UnityEngine;

namespace Tonbi
{
    /// <summary>Distant Enoshima-style island: fractal terrain with a plateau, rocky cliffs, a sandy/foam waterline, dense forest canopy, shore rocks and a few seaside buildings.</summary>
    public static class IslandBuilder
    {
        const float Cx = -430f, Cz = -330f, Rx = 136f, Rz = 94f;
        static float Edge(float a) { return 1f + .14f * Mathf.Sin(3f * a + .4f) + .08f * Mathf.Sin(7f * a + 2f) + .04f * Mathf.Sin(13f * a + 1f); }
        static float Fbm(float x, float z)
        {
            float v = 0f, amp = 1f, f = .022f, sum = 0f;
            for (int o = 0; o < 4; o++) { v += (Mathf.PerlinNoise(x * f + 37.1f * o, z * f + 91.7f * o) * 2f - 1f) * amp; sum += amp; amp *= .5f; f *= 2.1f; }
            return v / sum;
        }
        public static float Height(float x, float z)
        {
            float dx = (x - Cx) / Rx, dz = (z - Cz) / Rz, a = Mathf.Atan2(dz, dx), rn = Mathf.Sqrt(dx * dx + dz * dz) / Edge(a);
            if (rn > 1.15f) return -3f;
            float shape = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.34f, 1.0f, rn)); shape = Mathf.Pow(shape, .82f);
            float rough = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .42f, rn));
            float y = 54f * shape + Fbm(x, z) * 15f * rough * Mathf.Clamp01(shape * 2.4f);
            y += Mathf.Sin(a * 9f + rn * 7f) * 2.2f * rough * shape;
            if (rn > 1f) y = Mathf.Lerp(y, -3f, Mathf.InverseLerp(1f, 1.12f, rn));
            return y;
        }
        static float Slope(float x, float z)
        {
            float e = 3f, hx = Height(x + e, z) - Height(x - e, z), hz = Height(x, z + e) - Height(x, z - e);
            return Mathf.Sqrt(hx * hx + hz * hz) / (2f * e);
        }
        static Color Terrain(float x, float z, float y)
        {
            float s = Slope(x, z), n = Mathf.PerlinNoise(x * .09f, z * .09f), n2 = Mathf.PerlinNoise(x * .35f + 9f, z * .35f + 4f);
            Color forestLo = new Color(.08f, .22f, .12f), forestHi = new Color(.20f, .38f, .17f), grass = new Color(.34f, .50f, .22f);
            Color c = Color.Lerp(forestLo, forestHi, n * .7f + n2 * .3f);
            if (y > 38f) c = Color.Lerp(c, grass, Mathf.InverseLerp(38f, 52f, y) * .8f);
            Color rock = Color.Lerp(new Color(.34f, .31f, .27f), new Color(.52f, .48f, .42f), n2);
            c = Color.Lerp(c, rock, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.75f, 1.35f, s)));
            if (y < 14f) c = Color.Lerp(c, rock, Mathf.InverseLerp(14f, 5f, y) * .55f);
            if (y < 3.2f) c = Color.Lerp(c, new Color(.82f, .75f, .58f), Mathf.InverseLerp(3.2f, 1.2f, y) * Mathf.Clamp01(1.3f - s));
            if (y < 1.4f) c = Color.Lerp(c, new Color(.95f, .98f, .98f), Mathf.InverseLerp(1.4f, -.05f, y) * (.6f + .4f * n2));
            return c;
        }

        public static void Build(Transform world)
        {
            int nu = 220, nv = 52;
            Vector3[] v = new Vector3[nu * nv]; Color[] col = new Color[nu * nv];
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    float a = i * Mathf.PI * 2f / nu, rr = j / (float)(nv - 1) * 1.12f, e = Edge(a);
                    float x = Cx + Mathf.Cos(a) * rr * e * Rx, z = Cz + Mathf.Sin(a) * rr * e * Rz, y = Height(x, z);
                    v[j * nu + i] = new Vector3(x, y, z); col[j * nu + i] = Terrain(x, z, y);
                }
            int[] t = new int[nu * (nv - 1) * 6]; int k = 0;
            for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < nu; i++)
                {
                    int i2 = (i + 1) % nu, a0 = j * nu + i, b0 = j * nu + i2, c0 = (j + 1) * nu + i, d0 = (j + 1) * nu + i2;
                    t[k++] = a0; t[k++] = c0; t[k++] = b0; t[k++] = b0; t[k++] = c0; t[k++] = d0;
                }
            Mesh m = new Mesh(); m.name = "IslandTerrain"; m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = v; m.colors = col; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            var g = new GameObject("Island terrain"); g.transform.SetParent(world, false);
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = TonbiMat.Mountain();

            var rng = new System.Random(4242); var kit = new MeshKit(); int placed = 0;
            for (int tries = 0; tries < 6000 && placed < 760; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, rn = Mathf.Sqrt((float)rng.NextDouble()) * .98f, e = Edge(a);
                float x = Cx + Mathf.Cos(a) * rn * e * Rx, z = Cz + Mathf.Sin(a) * rn * e * Rz, y = Height(x, z);
                if (y < 3.2f || y > 57f || Slope(x, z) > .95f) continue;
                if (Mathf.Abs(x - (-420f)) < 14f && Mathf.Abs(z - (-330f)) < 14f) continue;     // keep the lighthouse clear
                float u = (float)rng.NextDouble(), sc = .7f + (float)rng.NextDouble() * .8f;
                if (rng.NextDouble() < .35)      // pine / cedar
                {
                    Color pc = Color.Lerp(new Color(.05f, .17f, .10f), new Color(.12f, .28f, .15f), u);
                    kit.Loft(new[] { new Ring(new Vector3(x, y - .6f, z), .7f * sc, .7f * sc, new Color(.2f, .14f, .09f)), new Ring(new Vector3(x, y + 1.5f * sc, z), 3.2f * sc, 3.2f * sc, pc),
                        new Ring(new Vector3(x, y + 4.5f * sc, z), 2f * sc, 2f * sc, pc), new Ring(new Vector3(x, y + 8.8f * sc, z), .1f, .1f, pc) }, 0, 7, Matrix4x4.identity);
                }
                else                              // broadleaf crown
                {
                    Color bc = Color.Lerp(new Color(.12f, .30f, .13f), new Color(.30f, .48f, .17f), u);
                    kit.Ellipsoid(new Vector3(x, y + 3.6f * sc, z), new Vector3(3.6f * sc, 3.0f * sc, 3.4f * sc), bc, Matrix4x4.identity, 4, 7);
                    kit.Ellipsoid(new Vector3(x + 1.6f * sc, y + 5.2f * sc, z - 1.0f * sc), new Vector3(2.4f * sc, 2.2f * sc, 2.3f * sc), Color.Lerp(bc, new Color(.4f, .55f, .22f), .35f), Matrix4x4.identity, 4, 7);
                }
                placed++;
            }
            for (int i = 0; i < 70; i++)         // shore rocks
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, rn = .88f + (float)rng.NextDouble() * .12f, e = Edge(a);
                float x = Cx + Mathf.Cos(a) * rn * e * Rx, z = Cz + Mathf.Sin(a) * rn * e * Rz, y = Height(x, z); if (y < -1f) continue;
                float s = 1.5f + (float)rng.NextDouble() * 3.5f; float tint = .85f + (float)rng.NextDouble() * .3f;
                kit.Ellipsoid(new Vector3(x, Mathf.Max(y, 0f) + s * .2f, z), new Vector3(s * 1.4f, s * .8f, s * 1.1f), new Color(.38f, .35f, .31f) * tint, Matrix4x4.identity, 4, 7);
            }
            Color[] walls = { new Color(.92f, .9f, .84f), new Color(.88f, .78f, .62f), new Color(.8f, .84f, .86f), new Color(.9f, .55f, .4f) };
            for (int i = 0; i < 14; i++)         // seaside shops and inns facing the mainland
            {
                float a = Mathf.PI * (.15f + .7f * (float)rng.NextDouble()), rn = .66f + (float)rng.NextDouble() * .18f, e = Edge(a);
                float x = Cx + Mathf.Cos(a) * rn * e * Rx, z = Cz + Mathf.Sin(a) * rn * e * Rz, y = Height(x, z); if (y < 3f || Slope(x, z) > .5f) continue;
                Vector3 size = new Vector3(5f + (float)rng.NextDouble() * 5f, 3.5f + (float)rng.NextDouble() * 3f, 4f + (float)rng.NextDouble() * 3f);
                Color wc = walls[rng.Next(walls.Length)];
                kit.Box(new Vector3(x, y + size.y * .5f, z), size, wc, Matrix4x4.identity);
                kit.Box(new Vector3(x, y + size.y + .35f, z), new Vector3(size.x + .8f, .7f, size.z + .8f), new Color(.5f, .27f, .2f), Matrix4x4.identity);
            }
            MeshKit.Make("Island forest rocks and shops", world, kit, TonbiMat.Lit(.1f));
        }
    }
}
