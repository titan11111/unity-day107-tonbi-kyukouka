using UnityEngine;

namespace Tonbi
{
    /// <summary>Detailed procedural cars (lofted shell, glasshouse, wheels with rims, lamps, bumpers, mirrors, plates). Nose points to +Z.</summary>
    public static class CarFactory
    {
        public enum Kind { Sedan, Suv, Compact, Van }
        public static readonly Color[] Paints = {
            new Color(.93f,.93f,.94f), new Color(.05f,.05f,.06f), new Color(.62f,.64f,.68f), new Color(.08f,.14f,.30f),
            new Color(.62f,.06f,.08f), new Color(.30f,.32f,.34f), new Color(.78f,.70f,.52f), new Color(.10f,.32f,.22f) };

        public static GameObject Make(string name, Transform parent, Kind kind, Color paint)
        {
            MeshKit k = new MeshKit(); Add(k, kind, paint);
            return MeshKit.Make(name, parent, k, TonbiMat.Lit(.55f));
        }

        public static void Add(MeshKit k, Kind kind, Color paint)
        {
            float sx = 1f, sy = 1f, sz = 1f, cab = 0f;
            switch (kind)
            {
                case Kind.Suv: sx = 1.04f; sy = 1.14f; cab = .10f; break;
                case Kind.Compact: sx = .95f; sy = .97f; sz = .82f; break;
                case Kind.Van: sx = 1.06f; sy = 1.30f; sz = 1.08f; cab = .18f; break;
            }
            Matrix4x4 xf = Matrix4x4.Scale(new Vector3(sx, sy, sz));
            Color under = new Color(.06f, .06f, .07f), glassT = new Color(.06f, .09f, .12f), glassB = new Color(.20f, .27f, .31f);
            Color paintLo = Color.Lerp(paint, Color.black, .12f);
            // lower shell: nose -> tail
            k.Loft(new[] {
                new Ring(new Vector3(0,.55f,2.32f), .55f,.22f, paint, under), new Ring(new Vector3(0,.60f,2.06f), .86f,.30f, paint, under),
                new Ring(new Vector3(0,.70f,1.30f), .93f,.39f, paint, under), new Ring(new Vector3(0,.72f,0f), .94f,.41f, paint, under),
                new Ring(new Vector3(0,.72f,-1.20f), .93f,.41f, paint, under), new Ring(new Vector3(0,.70f,-2.02f), .90f,.36f, paintLo, under),
                new Ring(new Vector3(0,.62f,-2.32f), .70f,.26f, paintLo, under) }, 1, 20, xf);
            // glasshouse (tinted glass) + roof skin
            float c0 = .95f - cab * .0f, top = 1.20f + cab;
            k.Loft(new[] {
                new Ring(new Vector3(0,1.10f,c0+.15f), .60f,.14f, glassT, glassB), new Ring(new Vector3(0,top,.55f), .79f,.32f+cab*.6f, glassT, glassB),
                new Ring(new Vector3(0,top+.02f,-.80f), .79f,.32f+cab*.6f, glassT, glassB), new Ring(new Vector3(0,1.08f+cab*.6f,-1.50f-cab), .66f,.20f, glassT, glassB) }, 1, 16, xf);
            k.Ellipsoid(new Vector3(0, top + .27f + cab * .55f, -.12f), new Vector3(.72f, .05f, .98f + cab * .5f), paint, xf, 4, 12);
            // pillars hint (dark strips) and door seams
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(new Vector3(.80f*s, 1.18f+cab*.5f, .62f), new Vector3(.04f,.34f,.07f), under, xf);
                k.Box(new Vector3(.80f*s, 1.18f+cab*.5f, -.95f-cab*.4f), new Vector3(.04f,.34f,.07f), under, xf);
                k.Box(new Vector3(.945f*s, .72f, -.05f), new Vector3(.02f,.30f,.02f), paintLo, xf);       // door seam
                k.Box(new Vector3(.945f*s, .72f, 1.05f), new Vector3(.02f,.30f,.02f), paintLo, xf);
                k.Box(new Vector3(.98f*s, 1.06f+cab*.5f, .78f), new Vector3(.16f,.10f,.2f), paint, xf);     // mirror
                k.Box(new Vector3(.95f*s, .48f, 0f), new Vector3(.05f,.12f,2.9f), under, xf);                // sill
            }
            float wr = .36f, wy = wr;
            for (int sd = -1; sd <= 1; sd += 2) for (int ax = -1; ax <= 1; ax += 2)
            {
                Vector3 c = new Vector3(sd * .87f, wy, ax * 1.38f * sz);
                Matrix4x4 w = Matrix4x4.identity;
                k.Ellipsoid(Vector3.Scale(c, new Vector3(sx, sy, 1)), new Vector3(.16f, wr, wr), new Color(.03f,.03f,.035f), w, 5, 16);
                k.Ellipsoid(Vector3.Scale(c, new Vector3(sx, sy, 1)) + new Vector3(sd * .12f, 0, 0), new Vector3(.05f, wr * .66f, wr * .66f), new Color(.78f,.8f,.84f), w, 4, 14);
                k.Ellipsoid(Vector3.Scale(c, new Vector3(sx, sy, 1)) + new Vector3(sd * .15f, 0, 0), new Vector3(.03f, wr * .22f, wr * .22f), new Color(.2f,.2f,.22f), w, 3, 8);
            }
            // lamps, grille, bumpers, plates
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ellipsoid(new Vector3(.62f*s, .76f, 2.00f), new Vector3(.22f,.10f,.09f), new Color(1f,.97f,.82f), xf, 4, 10);
                k.Ellipsoid(new Vector3(.68f*s, .80f, -2.20f), new Vector3(.22f,.08f,.06f), new Color(.85f,.05f,.06f), xf, 4, 10);
                k.Ellipsoid(new Vector3(.70f*s, .50f, 2.12f), new Vector3(.10f,.05f,.05f), new Color(1f,.75f,.25f), xf, 3, 8);
            }
            k.Box(new Vector3(0,.66f,2.27f), new Vector3(.90f,.20f,.07f), under, xf);
            k.Box(new Vector3(0,.40f,2.18f), new Vector3(1.72f,.20f,.34f), new Color(.10f,.10f,.12f), xf);
            k.Box(new Vector3(0,.42f,-2.26f), new Vector3(1.66f,.22f,.30f), new Color(.10f,.10f,.12f), xf);
            k.Box(new Vector3(0,.50f,2.30f), new Vector3(.46f,.12f,.03f), new Color(.95f,.95f,.9f), xf);
            k.Box(new Vector3(0,.56f,-2.36f), new Vector3(.46f,.12f,.03f), new Color(.95f,.95f,.9f), xf);
        }
    }
}
