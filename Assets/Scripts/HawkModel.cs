using UnityEngine;

namespace Tonbi
{
    /// <summary>Colour set for the procedural bird. Kite() follows a real black kite (トンビ): warm brown body, pale head with dark eye mask,
    /// yellow cere and feet, dark primaries with a pale window under the hand, forked tail.</summary>
    public struct HawkPalette
    {
        public Color bodyTop, bodyBot, head, covTop, flightTop, tipTop, covBot, flightBot, tipBot, window, tail, tailBot, beak, cere, leg, eye;

        public static HawkPalette Kite()
        {
            HawkPalette p = new HawkPalette();
            p.bodyTop = new Color(.40f, .28f, .18f); p.bodyBot = new Color(.55f, .39f, .25f); p.head = new Color(.66f, .54f, .41f);
            p.covTop = new Color(.45f, .32f, .20f); p.flightTop = new Color(.20f, .14f, .10f); p.tipTop = new Color(.13f, .10f, .08f);
            p.covBot = new Color(.56f, .38f, .22f); p.flightBot = new Color(.30f, .24f, .19f); p.tipBot = new Color(.16f, .13f, .11f);
            p.window = new Color(.84f, .76f, .58f); p.tail = new Color(.31f, .22f, .15f); p.tailBot = new Color(.50f, .40f, .30f);
            p.beak = new Color(.12f, .11f, .10f); p.cere = new Color(.96f, .79f, .20f); p.leg = new Color(.94f, .77f, .22f); p.eye = new Color(.04f, .03f, .02f);
            return p;
        }
        public static HawkPalette Gull()
        {
            HawkPalette p = new HawkPalette();
            p.bodyTop = new Color(.88f, .90f, .93f); p.bodyBot = new Color(.97f, .97f, .97f); p.head = new Color(.98f, .98f, .98f);
            p.covTop = new Color(.72f, .76f, .82f); p.flightTop = new Color(.66f, .70f, .76f); p.tipTop = new Color(.10f, .10f, .12f);
            p.covBot = new Color(.95f, .95f, .96f); p.flightBot = new Color(.85f, .87f, .90f); p.tipBot = new Color(.15f, .15f, .17f);
            p.window = new Color(.95f, .95f, .96f); p.tail = new Color(.94f, .94f, .95f); p.tailBot = new Color(.96f, .96f, .96f);
            p.beak = new Color(.95f, .72f, .15f); p.cere = new Color(.95f, .72f, .15f); p.leg = new Color(.95f, .55f, .3f); p.eye = new Color(.05f, .04f, .03f);
            return p;
        }
        public static HawkPalette Crow()
        {
            HawkPalette p = new HawkPalette();
            Color k = new Color(.07f, .07f, .09f), k2 = new Color(.12f, .12f, .15f);
            p.bodyTop = k; p.bodyBot = k2; p.head = k; p.covTop = k2; p.flightTop = k; p.tipTop = k; p.covBot = k2; p.flightBot = k; p.tipBot = k;
            p.window = k2; p.tail = k; p.tailBot = k2; p.beak = new Color(.05f, .05f, .05f); p.cere = p.beak; p.leg = new Color(.05f, .05f, .05f); p.eye = new Color(.5f, .4f, .2f);
            return p;
        }
    }

    /// <summary>Procedural hawk: lofted body, 3-joint wings with 6 spread primaries ("fingers"), forked tail, hooked beak, legs/talons.
    /// Pose() animates flap / stoop (swept-back dive) / perch (folded wings, tail down) / tail rudder.</summary>
    public class HawkModel : MonoBehaviour
    {
        [SerializeField] Transform shL, elL, wrL, shR, elR, wrR, tailT, legL, legR;
        [SerializeField] Transform[] finL = new Transform[6];
        [SerializeField] Transform[] finR = new Transform[6];
        HawkPalette pal;
        float phase, flapK, sweepK, grabK, strikeK;
        [SerializeField] Transform foldL, foldR, footAnchor, headT;
        public const float PerchPitch = 1.1f;                      // rad: body nose-up when perched (upright posture)

        // ---- chicken-style ground walk (roofs and sand) ----
        public const float WalkPitch = 0.05f;                      // rad: body almost level, like a hen
        public const float LegPivotX = .15f, LegPivotY = -.28f, LegPivotZ = .10f, LegReach = .66f;   // must match BuildLeg
        static readonly Vector3 HeadRest = new Vector3(0f, .16f, .91f);

        // lowest point of one foot (ankle pad and toe tip, see BuildLeg) in the body frame after the body pitch
        static float SoleY(float phi, float lift)
        {
            float ca = Mathf.Cos(WalkPitch), sa = Mathf.Sin(WalkPitch), cp = Mathf.Cos(phi), sp = Mathf.Sin(phi), best = 1000f;
            for (int i = 0; i < 2; i++)
            {
                float ly = i == 0 ? -.58f : -.66f, lz = i == 0 ? 0f : .27f;
                float yl = ly * cp - lz * sp, zl = ly * sp + lz * cp;
                best = Mathf.Min(best, (LegPivotY + lift + yl) * ca + (LegPivotZ + zl) * sa);
            }
            return best;
        }

        /// <summary>Gait for u (radians, one full left+right stride cycle = 2PI). Leg angles are local X rotations in degrees
        /// (positive = foot swings backward). lowest = lowest sole point in the body frame after the body pitch, so the owner can put the
        /// stance foot exactly on the floor: bodyCentreY = floorY - lowest * scale.</summary>
        public static void WalkGait(float u, float speed01, out float angR, out float angL, out float liftR, out float liftL, out float lowest)
        {
            float a = Mathf.Lerp(0.07f, 0.58f, Mathf.Sqrt(Mathf.Clamp01(speed01)));
            float base0 = WalkPitch;                                  // legs vertical in world while the body is pitched nose-up by WalkPitch
            float phR = base0 + a * Mathf.Sin(u), phL = base0 - a * Mathf.Sin(u);
            float lr = Mathf.Max(0f, -Mathf.Cos(u)), ll = Mathf.Max(0f, Mathf.Cos(u));   // swing phase = foot moving forward -> lift it
            liftR = .26f * speed01 * lr; liftL = .26f * speed01 * ll;
            angR = phR * Mathf.Rad2Deg; angL = phL * Mathf.Rad2Deg;
            float yr = SoleY(phR, liftR), yl = SoleY(phL, liftL);
            lowest = Mathf.Min(yr, yl);
        }
        public float diveSpeed01;
        public bool carrying;                                       // talons hold food
        public Transform FootAnchor { get { return footAnchor; } }

        static readonly float[] SegLen = { 1.2f, 1.1f, 0.7f };
        static readonly float[] LE0 = { .50f, .52f, .46f };
        static readonly float[] LE1 = { .52f, .46f, .34f };
        static readonly float[] TE0 = { -.80f, -.75f, -.60f };
        static readonly float[] TE1 = { -.75f, -.60f, -.30f };
        static readonly float[] FinLen = { .95f, 1.0f, 1.0f, .92f, .8f, .62f };

        static Color Cm(Color c, float m) { return new Color(c.r * m, c.g * m, c.b * m, 1f); }

        public void Build(HawkPalette p)
        {
            pal = p;
            Material lit = new Material(TonbiMat.Lit(0.22f));
            var feathers = Resources.Load<Texture2D>("Textures/KiteFeathers");
            if (feathers) { lit.SetTexture("_FeatherTex", feathers); lit.SetFloat("_FeatherMix", .62f); lit.EnableKeyword("TONBI_FEATHERS"); }
            lit.name = "Kite plumage";

            MeshKit k = new MeshKit();
            Color T = pal.bodyTop, B = pal.bodyBot, H = pal.head;
            Ring[] body = new Ring[] {
                new Ring(new Vector3(0,.10f,.87f),.12f,.14f,H),
                new Ring(new Vector3(0,.08f,.65f),.22f,.24f,H),
                new Ring(new Vector3(0,.06f,.48f),.31f,.32f,T,B),
                new Ring(new Vector3(0,0,.10f),.37f,.37f,T,B),
                new Ring(new Vector3(0,-.03f,-.32f),.31f,.29f,T,B),
                new Ring(new Vector3(0,-.05f,-.72f),.19f,.17f,T,B),
                new Ring(new Vector3(0,-.06f,-1.02f),.09f,.07f,pal.tail,pal.tailBot),
                new Ring(new Vector3(0,-.06f,-1.10f),.01f,.01f,pal.tail,pal.tailBot) };
            k.Loft(body, 1, 14, Matrix4x4.identity);
            MeshKit.Make("Body", transform, k, lit);
            BuildHead(lit);

            BuildWing(1, lit, out shR, out elR, out wrR, finR);
            BuildWing(-1, lit, out shL, out elL, out wrL, finL);

            tailT = MeshKit.Make("Tail", transform, TailMesh(), lit).transform;
            tailT.localPosition = new Vector3(0f, -0.05f, -1.0f);
            BuildLeg(1, lit, out legR);
            BuildLeg(-1, lit, out legL);
            foldR = MeshKit.Make("FoldR", transform, FoldWingMesh(1), lit).transform;
            foldL = MeshKit.Make("FoldL", transform, FoldWingMesh(-1), lit).transform;
            foldR.gameObject.SetActive(false); foldL.gameObject.SetActive(false);
            var fa = new GameObject("FootAnchor"); footAnchor = fa.transform;
            footAnchor.SetParent(legR, false); footAnchor.localPosition = new Vector3(0f, -.62f, .12f);
            Pose(0.016f, 0f, false, 0f, 0f, false);
        }

        void BuildHead(Material lit)
        {
            var k = new MeshKit();
            k.Ellipsoid(Vector3.zero,new Vector3(.205f,.19f,.27f),pal.head,Matrix4x4.identity,10,18);
            k.Loft(new[] {
                new Ring(new Vector3(0,-.025f,.23f),.07f,.065f,pal.cere),
                new Ring(new Vector3(0,-.03f,.30f),.057f,.06f,pal.cere),
                new Ring(new Vector3(0,-.035f,.34f),.045f,.052f,pal.beak),
                new Ring(new Vector3(0,-.07f,.40f),.022f,.04f,pal.beak),
                new Ring(new Vector3(0,-.11f,.395f),.006f,.008f,pal.beak) },1,10,Matrix4x4.identity);
            for(int side=-1;side<=1;side+=2)
            {
                k.Ellipsoid(new Vector3(side*.18f,.055f,.125f),new Vector3(.026f,.034f,.041f),pal.eye,Matrix4x4.identity,6,10);
                k.Ellipsoid(new Vector3(side*.166f,.095f,.12f),new Vector3(.05f,.021f,.083f),Cm(pal.head,.72f),Matrix4x4.identity,5,10);
                k.Ellipsoid(new Vector3(side*.201f,.064f,.135f),Vector3.one*.008f,Color.white,Matrix4x4.identity,4,6);
            }
            headT=MeshKit.Make("Kite head",transform,k,lit).transform;
            headT.localPosition=new Vector3(0,.16f,.91f);
        }

        void BuildWing(int sg, Material lit, out Transform sh, out Transform el, out Transform wr, Transform[] fins)
        {
            sh = MeshKit.Make(sg > 0 ? "ShoulderR" : "ShoulderL", transform, WingSeg(0, sg), lit).transform;
            sh.localPosition = new Vector3(.30f * sg, .08f, .05f);
            el = MeshKit.Make("Elbow", sh, WingSeg(1, sg), lit).transform;
            el.localPosition = new Vector3(SegLen[0] * sg, 0f, 0f);
            wr = MeshKit.Make("Wrist", el, WingSeg(2, sg), lit).transform;
            wr.localPosition = new Vector3(SegLen[1] * sg, 0f, 0f);
            for (int i = 0; i < 6; i++)
            {
                fins[i] = MeshKit.Make("Fin" + i, wr, FingerMesh(sg, i), lit).transform;
                fins[i].localPosition = new Vector3((SegLen[2] - 0.04f) * sg, 0.004f * i, Mathf.Lerp(-.30f, .28f, i / 5f));
            }
        }

        MeshKit WingSeg(int seg, int sg)
        {
            MeshKit k = new MeshKit();
            float len = SegLen[seg], l0 = LE0[seg], l1 = LE1[seg], t0 = TE0[seg], t1 = TE1[seg];
            float jagAmt = seg < 2 ? 1f : 0.4f;
            k.Panel(24, 12,
                (u, w) =>
                {
                    float le = Mathf.Lerp(l0, l1, u);
                    float te = Mathf.Lerp(t0, t1, u) - 0.05f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f)) * jagAmt;
                    float camber = 0.07f * Mathf.Sin(w * Mathf.PI) * (1f - 0.4f * u);
                    return new Vector3(sg * u * len, camber, Mathf.Lerp(le, te, w));
                },
                (u, w) => (0.02f + 0.075f * (1f - 0.65f * u)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(w * Mathf.PI)), 0.7f),
                (top, u, w) => WingCol(top, seg, u, w),
                Matrix4x4.identity);
            return k;
        }

        Color WingCol(bool top, int seg, float u, float w)
        {
            float bar = .86f + .14f * Mathf.Sin((u + seg) * 68f + w * 10f);
            bar *= .90f + .10f * Mathf.Sin(w * 42f + u * 8f);
            Color c;
            if (top)
            {
                if (seg == 2) c = pal.tipTop;
                else if (w < 0.42f) c = Color.Lerp(pal.covTop, Cm(pal.covTop, 0.8f), w * 2f);
                else c = pal.flightTop;
                if (seg < 2 && w > 0.34f && w < 0.46f) c = Color.Lerp(c, Cm(pal.covTop, 1.3f), 0.5f); // pale covert bar
            }
            else
            {
                if (seg == 2) c = (w > 0.12f && w < 0.88f && u < 0.9f) ? pal.window : pal.tipBot;       // white patch under the hand
                else c = w < 0.45f ? pal.covBot : pal.flightBot;
            }
            return Cm(c, bar);
        }

        MeshKit FingerMesh(int sg, int i)
        {
            MeshKit k = new MeshKit();
            float L = FinLen[i], fw = 0.17f;
            k.Panel(10, 4,
                (u, w) =>
                {
                    float wd = fw * (1f - 0.5f * u) * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(u, 6f)));
                    return new Vector3(sg * u * L, 0.03f * u * u * L, (w - 0.5f) * wd);
                },
                (u, w) => (0.012f + 0.02f * (1f - u)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(w * Mathf.PI)), 0.6f),
                (top, u, w) => top ? Cm(pal.tipTop, 1f + 0.25f * Mathf.Exp(-Mathf.Pow((w - 0.5f) * 6f, 2f))) : (u < 0.5f ? pal.window : pal.tipBot),
                Matrix4x4.identity);
            return k;
        }

        MeshKit TailMesh()
        {
            MeshKit k = new MeshKit();
            k.Panel(20, 16,
                (u, w) =>
                {
                    float uu = u * 2f - 1f;
                    float lenU = 0.95f + 0.30f * Mathf.Pow(Mathf.Abs(uu), 1.1f);   // centre shorter => forked (notched) tail
                    float wid = Mathf.Lerp(0.14f, 0.62f, Mathf.Pow(w, 0.8f));
                    return new Vector3(uu * wid, -0.09f * w * w, -w * lenU);
                },
                (u, w) => 0.012f * Mathf.Sin(w * Mathf.PI * 0.5f + 0.2f),
                (top, u, w) => Cm(top ? pal.tail : pal.tailBot, 0.85f + 0.15f * Mathf.Sin(w * 28f)),
                Matrix4x4.identity);
            return k;
        }

        /// <summary>Wing folded flat against the flank (vertical panel), tip crossing over the tail - what a perched raptor really looks like.</summary>
        MeshKit FoldWingMesh(int sg)
        {
            MeshKit k = new MeshKit();
            Color a = pal.covTop, b = pal.flightTop, c = pal.tipTop;
            Ring[] r = new Ring[] {
                new Ring(new Vector3(sg * .33f, .12f, .60f), .02f, .05f, a),
                new Ring(new Vector3(sg * .345f, .10f, .42f), .06f, .22f, a),
                new Ring(new Vector3(sg * .36f, .05f, .12f), .075f, .30f, Color.Lerp(a, b, .4f)),
                new Ring(new Vector3(sg * .34f, -.01f, -.30f), .07f, .26f, b),
                new Ring(new Vector3(sg * .27f, -.07f, -.80f), .055f, .20f, b),
                new Ring(new Vector3(sg * .17f, -.13f, -1.25f), .04f, .12f, c),
                new Ring(new Vector3(sg * .08f, -.17f, -1.65f), .02f, .04f, c),
                new Ring(new Vector3(sg * .06f, -.18f, -1.72f), .005f, .01f, c) };
            k.Loft(r, 1, 8, Matrix4x4.identity);
            return k;
        }

        void BuildLeg(int sg, Material lit, out Transform leg)
        {
            MeshKit k = new MeshKit();
            Color fe = pal.bodyBot, yl = pal.leg;
            Ring[] r = new Ring[] {
                new Ring(new Vector3(0f, 0f, 0f), .085f, .085f, fe),
                new Ring(new Vector3(0f, -.16f, 0f), .075f, .075f, fe),
                new Ring(new Vector3(0f, -.18f, 0f), .04f, .04f, yl),
                new Ring(new Vector3(0f, -.55f, 0f), .032f, .032f, yl),
                new Ring(new Vector3(0f, -.58f, 0f), .045f, .05f, yl) };
            k.Loft(r, 0, 8, Matrix4x4.identity);
            for (int t = -1; t <= 1; t++)
            {
                Ring[] toe = new Ring[] {
                    new Ring(new Vector3(0f, -.58f, 0f), .03f, .03f, yl),
                    new Ring(new Vector3(t * .07f, -.62f, .17f), .022f, .022f, yl),
                    new Ring(new Vector3(t * .09f, -.66f, .27f), .01f, .01f, pal.beak) };
                k.Loft(toe, 1, 6, Matrix4x4.identity);
            }
            leg = MeshKit.Make(sg > 0 ? "LegR" : "LegL", transform, k, lit).transform;
            leg.localPosition = new Vector3(.15f * sg, -.28f, .10f);
        }

        static void SetWing(Transform sh, Transform el, Transform wr, int sg, float shY, float shZ, float elY, float elZ, float wrY, float wrZ)
        {
            sh.localRotation = Quaternion.Euler(0f, sg * shY, sg * shZ);
            el.localRotation = Quaternion.Euler(0f, sg * elY, sg * elZ);
            wr.localRotation = Quaternion.Euler(0f, sg * wrY, sg * wrZ);
        }

        /// <summary>perchK 0..1 folds the wings; diving sweeps them back and extends the talons; flapBurst&gt;0 flaps.</summary>
        public void Pose(float dt, float perchK, bool diving, float roll, float flapBurst, bool stunned, float strike = 0f, float walk = 0f, float walkPhase = 0f, float walkSpeed01 = 0f)
        {
            if (shR == null) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);
            flapK += ((flapBurst > 0f ? 1f : 0f) - flapK) * Mathf.Min(1f, dt * 10f);
            sweepK += ((diving ? Mathf.Lerp(.45f, .85f, diveSpeed01) : 0f) - sweepK) * Mathf.Min(1f, dt * 7f);
            grabK += ((diving ? 1f : 0f) - grabK) * Mathf.Min(1f, dt * 6f);
            phase += dt * (Mathf.Lerp(1.3f, 8.5f, flapK) + (stunned ? 6f : 0f));
            float amp = stunned ? 55f : Mathf.Lerp(2.5f, 36f, flapK);
            float s0 = Mathf.Sin(phase), s1 = Mathf.Sin(phase - 0.7f), s2 = Mathf.Sin(phase - 1.4f);
            float p = perchK, w = Mathf.Clamp01(walk), pw = Mathf.Max(p, w);   // pw: wings folded by either perch or walk
            if (headT)
            {
                // hen-style head: thrusts forward on every step, glances around while standing still
                float bob = Mathf.Sin(walkPhase * 2f - .6f), nod = Mathf.Sin(walkPhase * 2f + .4f);
                float look = Mathf.Sin(Time.time * 1.1f) * 22f * (1f - walkSpeed01) + Mathf.Sin(Time.time * 2.3f) * 5f;
                headT.localRotation = Quaternion.Euler(p * PerchPitch * Mathf.Rad2Deg + w * (-WalkPitch * Mathf.Rad2Deg + 7f * nod * walkSpeed01 + 9f), Mathf.Sin(Time.time * .7f) * 9f * p + look * w, 0);
                headT.localPosition = HeadRest + new Vector3(0f, w * .02f * nod * walkSpeed01, w * (.04f + .09f * bob * walkSpeed01));
            }
            strikeK += (Mathf.Clamp01(strike) - strikeK) * Mathf.Min(1f, dt * 9f);
            float st = strikeK * (1f - p);
            bool folded = pw > 0.5f;
            if (foldR != null && foldR.gameObject.activeSelf != folded)
            {
                foldR.gameObject.SetActive(folded); foldL.gameObject.SetActive(folded);
                shR.gameObject.SetActive(!folded); shL.gameObject.SetActive(!folded);
            }

            // stoop: swept-back M shape (shoulder up, elbow/wrist bent down) / strike: wings flared high & forward for braking
            float flut = 6f * Mathf.Sin(Time.time * 22f);
            float shZ = 7f + amp * s0 + 15f * sweepK;
            float elZ = -3f + amp * 0.7f * s1 - 36f * sweepK;
            float wrZ = -10f + amp * 0.9f * s2 - 10f * sweepK;
            float shY = 4f + 22f * sweepK;
            float elY = 25f * sweepK;
            float wrY = 6f + 32f * sweepK;
            shZ = Mathf.Lerp(shZ, 52f + flut, st); elZ = Mathf.Lerp(elZ, 8f, st); wrZ = Mathf.Lerp(wrZ, 20f + flut, st);
            shY = Mathf.Lerp(shY, -12f, st); elY = Mathf.Lerp(elY, 0f, st); wrY = Mathf.Lerp(wrY, 0f, st);
            shZ = Mathf.Lerp(shZ, -32f, pw); elZ = Mathf.Lerp(elZ, -10f, pw); wrZ = Mathf.Lerp(wrZ, -6f, pw);
            shY = Mathf.Lerp(shY, 80f, pw); elY = Mathf.Lerp(elY, -165f, pw); wrY = Mathf.Lerp(wrY, 160f, pw);
            SetWing(shR, elR, wrR, 1, shY, shZ, elY, elZ, wrY, wrZ);
            SetWing(shL, elL, wrL, -1, shY, shZ, elY, elZ, wrY, wrZ);

            float spread = Mathf.Lerp(1f, 0.35f, Mathf.Max(sweepK, pw)) * (1f + 0.25f * st);
            for (int i = 0; i < 6; i++)
            {
                float fy = Mathf.Lerp(24f, -14f, i / 5f) * spread;
                float fz = (i * 3f + 6f + 3f * Mathf.Sin(Time.time * 2.5f + i)) * (1f - 0.5f * sweepK) * (1f - pw);
                finR[i].localRotation = Quaternion.Euler(0f, fy, fz);
                finL[i].localRotation = Quaternion.Euler(0f, -fy, -fz);
            }

            float tw = Mathf.Clamp(roll * 18f, -25f, 25f);
            float tb = Mathf.Lerp(6f + 12f * sweepK, -58f, st);
            tb = Mathf.Lerp(tb, -(90f - PerchPitch * Mathf.Rad2Deg), p);      // perched: tail hangs straight down
            tb = Mathf.Lerp(tb, 7f + 6f * Mathf.Sin(walkPhase * 2f) * walkSpeed01, w * (1f - p));   // walking: tail trails level behind, bobbing a little
            tailT.localRotation = Quaternion.Euler(tb, 0f, -tw);
            float fan = 1f + 0.25f * Mathf.Abs(roll) - 0.35f * sweepK + 0.55f * st;
            tailT.localScale = new Vector3(Mathf.Max(0.5f, fan), 1f, 1f);

            float tuck = carrying ? 42f : 78f;
            float legA = Mathf.Lerp(tuck, -50f, st);
            legA = Mathf.Lerp(legA, PerchPitch * Mathf.Rad2Deg, p);           // perched: shanks vertical in world space
            float gAR = legA, gAL = legA, gLR = 0f, gLL = 0f;
            if (w > 0.001f)
            {
                float angR, angL, liftR, liftL, lowest;
                WalkGait(walkPhase, walkSpeed01, out angR, out angL, out liftR, out liftL, out lowest);
                gAR = Mathf.Lerp(legA, angR, w); gAL = Mathf.Lerp(legA, angL, w); gLR = liftR * w; gLL = liftL * w;
            }
            legL.localRotation = Quaternion.Euler(gAL, 0f, 0f);
            legR.localRotation = Quaternion.Euler(gAR, 0f, 0f);
            legR.localPosition = new Vector3(LegPivotX, LegPivotY + gLR, LegPivotZ);
            legL.localPosition = new Vector3(-LegPivotX, LegPivotY + gLL, LegPivotZ);
            Vector3 ls = Vector3.one * (1f + 0.2f * st);
            legL.localScale = ls; legR.localScale = ls;
        }
    }
}
