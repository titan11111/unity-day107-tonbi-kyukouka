using UnityEngine;

namespace Tonbi
{
    /// <summary>
    /// Port of the web prototype's flight model (stepBird).
    /// Convention: yaw = clockwise from +Z toward +X (Unity). Right stick => right bank => yaw increases.
    /// Speed range 16..76 m/s, energy exchange between pitch and speed, coordinated-turn yaw, dive-assist toward the locked target.
    /// </summary>
    public class BirdController : MonoBehaviour
    {
        [Header("Tuning (same values as the web prototype)")]
        public float minSpeed = 16f, maxSpeed = 76f, cruiseSpeed = 26f;
        public float diveAccel = 22f, gravityAlong = 30f, flapCooldown = 0.9f;
        public float turnK = 28f;           // yawRate = turnK * tan(roll) / max(v,16)
        public float bounds = 230f;

        [Header("State (read only)")]
        public float yaw = 0.9f, pitch = -0.12f, roll, v = 30f, vy;
        public float gForce = 1f, flapCD, invuln, diveStartY;
        public bool diving;
        public int hp = 3;
        public Vector3 prevPos;
        public Transform visual;            // child that gets pitch/roll applied (optional)

        [Header("Perch / knockback (v2)")]
        public BuildingObstacle perch; public float perchT, perchCool, stun, perchK; public bool perchHealed; public Vector3 kb;

        [Header("Ground walk (roofs and sand): hen-style tokotoko")]
        public bool grounded;                     // standing on the sand (perch != null means standing on a roof)
        public float groundY, groundCool, walkK, walkU, walkV, walkSpeed01;
        public Vector3 skid;                      // touch-down slide, decays quickly
        public const float WalkSpeed = 3.2f, RunMul = 1.7f;
        public bool Standing { get { return perch != null || grounded; } }
        bool hinted;
        /// <summary>(title, sub, impactSpeed). impactSpeed &lt; 0: info toast only. 0: toast. &gt;0: collision.</summary>
        public System.Action<string, string, float> OnImpact;
        Transform wingL, wingR, tailT; Vector3 wlP, wrP, wS, tailP;

        void Awake()
        {
            wingL = transform.Find("WingL"); wingR = transform.Find("WingR"); tailT = transform.Find("Tail");
            if (wingL) { wlP = wingL.localPosition; wS = wingL.localScale; } if (wingR) wrP = wingR.localPosition; if (tailT) tailP = tailT.localPosition;
        }

        void Reset() { visual = transform; }

        public void ResetBird(Vector3 pos)
        {
            transform.position = pos; yaw = -.72f; pitch = -0.12f; roll = 0; v = 30; vy = 0; hp = 3; invuln = 0; flapCD = 0; diving = false;
            prevPos = pos; perch = null; perchK = 0; stun = 0; kb = Vector3.zero; perchCool = 0;
            grounded = false; groundCool = 0; walkK = 0; walkU = 0; walkV = 0; walkSpeed01 = 0; skid = Vector3.zero; hinted = false; ApplyTransform();
        }

        public static Vector3 Forward(float yaw, float pitch)
            => new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(yaw) * Mathf.Cos(pitch));

        public void TitlePose()
        {
            // title screen: the kite wheels over the bay, so the first thing you see is flight
            float a = Time.time * .17f;
            transform.position = new Vector3(55f + Mathf.Cos(a) * 60f, 36f + Mathf.Sin(a * 2f) * 2.5f, 8f + Mathf.Sin(a) * 60f); prevPos = transform.position;
            yaw = -a; pitch = 0; roll = .22f * 1f; perchK = 0; v = 22f; diving = false; grounded = false; walkK = 0;
            transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, roll * Mathf.Rad2Deg);
        }

        public void DoFlap()
        {
            if (Standing) { TonbiAudio.Play(7); Launch(false); return; }
            if (flapCD > 0) return;
            TonbiAudio.Play(1);
            flapCD = flapCooldown; v = Mathf.Min(78f, v + 14f); vy = Mathf.Max(vy, 13f);
        }

        public void Step(float dt, Vector2 stick, bool diveHeld, bool live, TargetInfo lockTarget)
        {
            perchCool = Mathf.Max(0, perchCool - dt); groundCool = Mathf.Max(0, groundCool - dt);
            perchK = Mathf.MoveTowards(perchK, 0f, 5f * dt);      // the upright perch pose is only used on the title screen
            walkK += ((Standing ? 1f : 0f) - walkK) * Mathf.Min(1, 9 * dt);
            if (Standing && !live) Release();
            if (Standing) { StepWalk(dt, stick, diveHeld); return; }
            float sx = stick.x, sy = stick.y;
            if (stun > 0) { sx *= 0.15f; sy *= 0.15f; }
            if (!live) { sx = 0.3f; sy = Mathf.Clamp((62 - transform.position.y) * 0.03f, -0.35f, 0.35f); }
            bool d = diveHeld && live && stun <= 0;
            if (d && !diving) diveStartY = transform.position.y;
            diving = d;
            flapCD = Mathf.Max(0, flapCD - dt);

            float tp = sy * 0.8f, ay = 0; bool locked = false;
            if (diving)
            {
                if (lockTarget.valid)
                {
                    Vector3 to = lockTarget.pos - transform.position;
                    float hd = Mathf.Max(0.001f, new Vector2(to.x, to.z).magnitude);
                    tp = Mathf.Clamp(Mathf.Atan2(to.y, hd), -1.3f, 0.25f);
                    ay += Mathf.Clamp(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * 3.4f, -2.6f, 2.6f);
                    locked = true;
                }
                else tp = -0.8f + sy * 0.35f;
                v += diveAccel * dt;
            }
            Vector3 p = transform.position;
            if (!locked && p.y < 16 && tp < 0.1f) tp = Mathf.Max(tp, 0.12f * (1 - p.y / 16f) + 0.05f);
            if (p.y > 135) tp = Mathf.Min(tp, -0.15f);
            float outside = Mathf.Max(Mathf.Abs(p.x) - bounds, p.z - 430f, -170 - p.z);
            if (outside > 0 && live)
                ay += Mathf.Clamp(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, Mathf.Atan2(-p.x, 60 - p.z) * Mathf.Rad2Deg) * Mathf.Deg2Rad * 2.6f, -2.2f, 2.2f);

            if (v < 19 && tp > 0) tp *= 0.4f;
            // right input / right turn (ay>0) => right bank (roll > 0)
            float rollTarget = Mathf.Clamp(sx * 1.05f + ay * 0.4f, -1.15f, 1.15f);
            roll += (rollTarget - roll) * Mathf.Min(1, 4.2f * dt);
            float yawRate = turnK * Mathf.Tan(roll) / Mathf.Max(v, 16f) + ay * 0.6f;
            float pp = pitch;
            pitch += (tp - pitch) * Mathf.Min(1, (diving ? 3.2f : 2.0f) * dt * 1.6f);
            pitch = Mathf.Clamp(pitch, -1.35f, 1.05f);
            float gT = 1f / Mathf.Cos(Mathf.Clamp(roll, -1.3f, 1.3f)) + v * ((pitch - pp) / Mathf.Max(dt, 1e-4f)) / 29f;
            gForce += (Mathf.Clamp(gT, -2, 8) - gForce) * Mathf.Min(1, 6 * dt);
            v += -Mathf.Sin(pitch) * gravityAlong * dt;
            v += (cruiseSpeed - v) * 0.6f * dt;
            v = Mathf.Clamp(v, minSpeed, maxSpeed);
            yaw += yawRate * dt;

            float th = Thermal.LiftAt(p);
            if (th > 0 && live) vy += 26f * th * (1 + 0.6f * Mathf.Min(1, Mathf.Abs(roll) / 0.8f)) * dt;

            prevPos = p;
            p += Forward(yaw, pitch) * (v * dt);
            p.y += vy * dt; vy *= Mathf.Exp(-3 * dt);
            if (live) p += WeatherSystem.WindVec * dt;   // wind drift
            if (p.y < 1.2f) { p.y = 1.2f; pitch = Mathf.Max(pitch, 0.04f); v *= 0.985f; }
            transform.position = p;
            if (live)
            {
                if (stun <= 0 && TryLand(stick.y)) { ApplyTransform(); return; }
                CollideBuildings(); if (perch != null) { ApplyTransform(); return; } CollideTrees();
            }
            if (stun > 0) { stun -= dt; transform.position += kb * dt; kb *= Mathf.Exp(-4.5f * dt); }
            if (invuln > 0) invuln -= dt;
            ApplyTransform();
        }

        // ---------------- standing / walking (roof or sand) ----------------
        /// <summary>Body-centre height above the floor so the stance foot (heel or toe) touches it exactly - this is what stops the
        /// bird sinking into roofs. Uses the same gait maths as HawkModel.Pose.</summary>
        float StandOffset()
        {
            float aR, aL, lR, lL, low;
            HawkModel.WalkGait(walkU, walkSpeed01, out aR, out aL, out lR, out lL, out low);
            return -low * transform.lossyScale.y + 0.02f;
        }

        void StepWalk(float dt, Vector2 stick, bool run)
        {
            perchT += dt; v = 0; vy = 0; diving = false; roll = 0; pitch = HawkModel.WalkPitch;
            if (stun > 0) stun -= dt;
            if (invuln > 0) invuln -= dt;
            if (invuln > 1.4f) { Launch(false); ApplyTransform(); return; }       // swatted: bolt into the air
            bool roof = perch != null;
            if (roof && run && perchT > 0.35f) { Launch(true); ApplyTransform(); return; }   // roof ambush dive
            float sx = stun > 0 ? 0f : stick.x, sy = stun > 0 ? 0f : stick.y;

            yaw += sx * 2.6f * dt;
            float mul = (!roof && run) ? RunMul : 1f;
            float target = Mathf.Abs(sy) < 0.08f ? 0f : (sy > 0f ? sy * WalkSpeed * mul : sy * WalkSpeed * 0.45f);
            walkV += (target - walkV) * Mathf.Min(1, 9 * dt);
            walkSpeed01 = Mathf.Clamp01(Mathf.Abs(walkV) / (WalkSpeed * RunMul));
            walkU += dt * (walkV < 0 ? -1f : 1f) * (walkSpeed01 > 0.01f ? 4f + 11f * walkSpeed01 : 0f);
            walkU = Mathf.Repeat(walkU, Mathf.PI * 2f);

            prevPos = transform.position;
            Vector3 dir = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
            Vector3 p = prevPos + (dir * walkV + skid) * dt;
            skid *= Mathf.Exp(-5f * dt);

            if (roof)
            {
                var b = perch;
                float mx = b.hw + 0.35f, mz = b.hd + 0.35f;
                if (Mathf.Abs(p.x - b.cx) > mx || Mathf.Abs(p.z - b.cz) > mz)
                {
                    if (perchT > 0.4f && Mathf.Abs(walkV) > 0.3f) { StepOff(); transform.position = p; ApplyTransform(); return; }   // walked off the edge
                    p.x = Mathf.Clamp(p.x, b.cx - mx, b.cx + mx); p.z = Mathf.Clamp(p.z, b.cz - mz, b.cz + mz);
                }
                p.y = b.top + StandOffset();
            }
            else
            {
                float shore = CoastalEnvironment.ShoreZ(p.x) + 1f;                  // never wade into the sea
                if (p.z < shore) p.z = shore;
                if (p.z > 148f) p.z = 148f;                                         // sea wall
                p.x = Mathf.Clamp(p.x, -bounds, bounds);
                foreach (var b in BuildingObstacle.All)
                {
                    float dx = p.x - b.cx, dz = p.z - b.cz, px = b.hw + 0.9f - Mathf.Abs(dx), pz = b.hd + 0.9f - Mathf.Abs(dz);
                    if (px <= 0 || pz <= 0) continue;
                    if (px < pz) p.x = b.cx + Mathf.Sign(dx == 0 ? 1 : dx) * (b.hw + 0.9f); else p.z = b.cz + Mathf.Sign(dz == 0 ? 1 : dz) * (b.hd + 0.9f);
                }
                foreach (var t in TreeObstacle.All)
                {
                    var tp = t.transform.position; float dx = p.x - tp.x, dz = p.z - tp.z, d = Mathf.Sqrt(dx * dx + dz * dz), rr = t.r + 0.8f;
                    if (d < rr) { Vector3 n = d > 0.01f ? new Vector3(dx / d, 0, dz / d) : Vector3.right; p.x = tp.x + n.x * rr; p.z = tp.z + n.z * rr; }
                }
                p.y = groundY + StandOffset();
            }
            transform.position = p;
            if (perchT > 3f && !perchHealed) { perchHealed = true; if (hp < 3) { hp++; OnImpact?.Invoke("羽を休めた", "HP回復", -1); } }
            ApplyTransform();
        }

        bool TryLand(float stickY)
        {
            if (diving || groundCool > 0f) return false;
            Vector3 p = transform.position;
            float feet = p.y - StandOffset();
            if (feet > 3.2f) return false;
            bool overSand = p.z > CoastalEnvironment.ShoreZ(p.x) + 2f && p.z < 146f && Mathf.Abs(p.x) < bounds;
            if (!overSand) return false;
            if (stickY > -0.35f)
            {
                if (!hinted && feet < 2.4f) { hinted = true; OnImpact?.Invoke("着地できるよ", "スティックを下に引くと砂浜に降りる", -1); }
                return false;
            }
            grounded = true; groundY = 0f; perch = null; perchT = 0; perchHealed = false; diving = false;
            Vector3 f = Forward(yaw, 0f);
            skid = new Vector3(f.x, 0, f.z) * Mathf.Min(v, 30f) * 0.35f;
            v = 0; vy = 0; walkV = 0; walkSpeed01 = 0; pitch = HawkModel.WalkPitch; roll = 0;
            p.y = groundY + StandOffset(); transform.position = p;
            OnImpact?.Invoke("着地！", "スティック＝トコトコ歩く　急降下ボタン＝ダッシュ　羽ばたき＝離陸", -1);
            return true;
        }

        void LandOnRoof(BuildingObstacle b, Vector3 p)
        {
            perch = b; grounded = false; perchT = 0; perchHealed = false; diving = false;
            Vector3 f = Forward(yaw, 0f);
            skid = new Vector3(f.x, 0, f.z) * Mathf.Min(v, 24f) * 0.12f;
            v = 0; vy = 0; walkV = 0; walkSpeed01 = 0; pitch = HawkModel.WalkPitch; roll = 0;
            p.y = b.top + StandOffset(); transform.position = p;
            OnImpact?.Invoke("とまった！", "スティック＝トコトコ歩く　急降下＝奇襲　羽ばたき＝離陸", -1);
        }

        void Launch(bool ambush)
        {
            bool fromSand = grounded;
            perch = null; grounded = false; perchCool = 1.2f; groundCool = 1.0f; roll = 0; walkV = 0; skid = Vector3.zero;
            if (ambush) { v = 34; pitch = -0.7f; diving = true; diveStartY = transform.position.y; }
            else if (fromSand) { v = 26; pitch = 0.45f; vy = 15; flapCD = flapCooldown; }
            else { v = 30; pitch = 0.35f; vy = 14; flapCD = flapCooldown; }
        }
        void StepOff()   // walked off the roof edge: drop into a glide
        {
            perch = null; grounded = false; perchCool = 0.9f; groundCool = 0.6f; walkV = 0; skid = Vector3.zero;
            v = 20f; pitch = 0f; vy = 0f; roll = 0; flapCD = 0;
        }
        void Release()   // run ended while standing
        {
            perch = null; grounded = false; perchCool = 1f; groundCool = 1f; v = 26; pitch = 0.2f; vy = 8; walkV = 0; skid = Vector3.zero;
        }

        // ---------------- collisions ----------------
        void CollideBuildings()
        {
            Vector3 p = transform.position; float so = StandOffset();
            foreach (var b in BuildingObstacle.All)
            {
                if (Mathf.Abs(p.x - b.cx) > b.hw + 0.6f || Mathf.Abs(p.z - b.cz) > b.hd + 0.6f) continue;
                if (p.y <= b.top + so + 0.25f && p.y >= b.roof - 0.3f && prevPos.y >= b.roof - 0.3f && perchCool <= 0)
                { LandOnRoof(b, p); return; }
                if (p.y < b.roof - 0.3f)
                {
                    float dx = p.x - b.cx, dz = p.z - b.cz, px = b.hw + 0.6f - Mathf.Abs(dx), pz = b.hd + 0.6f - Mathf.Abs(dz); Vector3 n;
                    if (px < pz) { n = new Vector3(Mathf.Sign(dx == 0 ? 1 : dx), 0, 0); p.x = b.cx + n.x * (b.hw + 1.2f); }
                    else { n = new Vector3(0, 0, Mathf.Sign(dz == 0 ? 1 : dz)); p.z = b.cz + n.z * (b.hd + 1.2f); }
                    transform.position = p; Knockback(n, "ビルに激突！", "壁にぶつかった"); return;
                }
            }
        }
        void CollideTrees()
        {
            Vector3 p = transform.position;
            foreach (var t in TreeObstacle.All)
            {
                var tp = t.transform.position;
                if (Mathf.Abs(p.x - tp.x) > t.r + 1.2f || Mathf.Abs(p.z - tp.z) > t.r + 1.2f || p.y > t.h + 0.5f) continue;
                float dx = p.x - tp.x, dz = p.z - tp.z, d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < t.r + 0.8f)
                {
                    Vector3 n = d > 0.01f ? new Vector3(dx / d, 0, dz / d) : Vector3.right;
                    p.x = tp.x + n.x * (t.r + 1.4f); p.z = tp.z + n.z * (t.r + 1.4f); transform.position = p;
                    Knockback(n, "木に激突！", "枝でノックバック"); return;
                }
            }
        }
        void Knockback(Vector3 n, string title, string sub)
        {
            TonbiAudio.Play(3, .4f);
            float sp = v, K = 16f + sp * 0.55f;
            kb = new Vector3(n.x, 0, n.z) * K; v = Mathf.Max(16f, sp * 0.3f); vy = 10f; pitch = 0.5f; diving = false; stun = 0.8f; roll = (Random.value < .5f ? -1 : 1) * 1.1f;
            OnImpact?.Invoke(title, sub, Mathf.Max(0.01f, sp));
        }

        void ApplyTransform()
        {
            float pk = perchK;   // perched pose: chest up, wings folded against the body, tail hangs down
            float pt = pitch * (1 - pk) + 0.62f * pk, yw = yaw + Mathf.Sin(Time.time * 0.7f) * 0.05f * pk;
            transform.rotation = Quaternion.Euler(-pt * Mathf.Rad2Deg, yw * Mathf.Rad2Deg, -roll * (1 - pk) * Mathf.Rad2Deg);
            if (wingL) { wingL.localPosition = Vector3.Lerp(wlP, new Vector3(-0.5f, -0.05f, -0.2f), pk); wingL.localScale = Vector3.Lerp(wS, new Vector3(0.15f, 0.7f, 1.6f), pk); }
            if (wingR) { wingR.localPosition = Vector3.Lerp(wrP, new Vector3(0.5f, -0.05f, -0.2f), pk); wingR.localScale = Vector3.Lerp(wS, new Vector3(0.15f, 0.7f, 1.6f), pk); }
            if (tailT) { tailT.localRotation = Quaternion.Euler(30f * pk, 0, 0); tailT.localPosition = tailP + new Vector3(0, -0.25f * pk, 0); }
        }
    }

    public struct TargetInfo { public bool valid; public Vector3 pos; }

}
