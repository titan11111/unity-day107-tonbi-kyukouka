using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    [System.Serializable] public struct FoodDef { public string name; public int pts; public Color color; }

    /// <summary>Rules: 90 s, lock-on cone, grab detection, stealth bonus, combo, counter-attack, slow-mo snatch cinematic.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public BirdController bird; public CameraRig cam;
        public List<HumanAI> humans = new List<HumanAI>();
        public Light sun;

        public bool playing, hasRun; public float time = 90, elapsed, timeScaleSim = 1f;
        public int score, combo, maxCombo, count, stealthCount, fishCount; public float lastGrab = -99;
        public HumanAI lockTarget; public float lockDist = 1e9f;
        public string toast, toastSub; public float toastT;
        public string cutName; public Color cutColor; public float cutT; public string cutSub;
        public int best; public float heat, SimDt;
        public readonly List<string> haul = new List<string>(); public float endedAt; public string cutIcon;

        public static readonly FoodDef[] Foods = {
            new FoodDef{name="ドーナツ", pts=100, color=new Color(1f,.5f,.69f)}, new FoodDef{name="ソフトクリーム", pts=150, color=new Color(.31f,.72f,.94f)},
            new FoodDef{name="チュロス", pts=130, color=new Color(.88f,.54f,.18f)}, new FoodDef{name="ポテト", pts=120, color=new Color(.91f,.66f,0f)},
            new FoodDef{name="クレープ", pts=140, color=new Color(1f,.56f,.42f)}, new FoodDef{name="たこ焼き", pts=110, color=new Color(.66f,.38f,.16f)} };

        void Awake() { Instance = this; best = PlayerPrefs.GetInt("tonbi_best", 0); }
        void Start() { if (bird) bird.OnImpact = HandleImpact; if (!GetComponent<FishSchool>()) gameObject.AddComponent<FishSchool>(); if (!GetComponent<RoadLife>()) gameObject.AddComponent<RoadLife>(); if (!GetComponent<NatureLife>()) gameObject.AddComponent<NatureLife>(); if (!GetComponent<RealismSetup>()) gameObject.AddComponent<RealismSetup>(); }
        void OnApplicationFocus(bool focused) { if (!focused) TonbiInput.Reset(); }
        void OnApplicationPause(bool paused) { if (paused) TonbiInput.Reset(); }

        void HandleImpact(string t, string s, float speed)
        {
            if (speed <= 0) { Toast(t, s); return; }
            cam.Shake(0.9f);
            if (speed > 34 && bird.invuln <= 0) HitBird(t, s); else Toast(t, "ガツン！");
        }

        public void GiveFood(HumanAI h)
        {
            h.foodIndex = Random.Range(0, Foods.Length);
            Snacks.Show(h.foodAnchor, h.foodIndex);
        }
        void TakeFood(HumanAI h) { h.foodIndex = -1; Snacks.Show(h.foodAnchor, -1); }

        public void StartGame()
        {
            TonbiInput.Reset();
            hasRun = true;
            if (TonbiAudio.Instance) TonbiAudio.Instance.Unlock(); TonbiAudio.Play(7); TonbiAudio.Call();
            heat = 0; score = combo = maxCombo = count = stealthCount = fishCount = 0; time = 90; elapsed = 0; lastGrab = -99; playing = true; lockTarget = null;
            bird.ResetBird(new Vector3(146, 55, 4));
            foreach (var h in humans) { if (!h.HasFood) GiveFood(h); h.ResetHuman(); }
            cam.Snap();
            if (FishSchool.Instance) FishSchool.Instance.ResetAll();
            if (RoadLife.Instance) RoadLife.Instance.ResetRivals();
            if (NatureLife.Instance) NatureLife.Instance.ResetAll();
            wildCount = 0; haul.Clear();
            Toast("鷹の目で、獲物を探せ！", "印を見つけたら「急降下」");
        }

        void Update()
        {
            TonbiInput.Poll();
            if (!playing && TonbiInput.SubmitPressed) StartGame();
            float rdt = Mathf.Min(Time.deltaTime, 1 / 20f);
            cam.UpdateCine(rdt);
            float dt = rdt * cam.timeScale; SimDt = dt; heat = Mathf.Max(0, heat - 0.04f * dt);
            toastT = Mathf.Max(0, toastT - rdt); cutT = Mathf.Max(0, cutT - rdt);
            if (playing) { elapsed += dt; time -= dt; if (time <= 0) { time = 0; EndGame(); } }

            UpdateLock();
            if (TonbiInput.FlapPressed && playing) bird.DoFlap();
            TargetInfo ti = lockTarget && lockTarget.HasFood ? new TargetInfo { valid = true, pos = lockTarget.FoodPos } : default;
            var stick = TonbiInput.Stick;
            if (NatureLife.Instance && playing)
            {
                Vector3 bp = bird.transform.position, preyPos; float preyScore;
                if (NatureLife.Instance.Lock(bp, BirdController.Forward(bird.yaw, bird.pitch), out preyPos, out preyScore))
                {
                    float humanScore = ti.valid ? (ti.pos - bp).magnitude * (2.3f - Vector3.Dot((ti.pos - bp).normalized, BirdController.Forward(bird.yaw, bird.pitch))) : 1e9f;
                    if (preyScore < humanScore) { ti = new TargetInfo { valid = true, pos = preyPos }; lockTarget = null; }
                }
            }
            if (!hasRun && GetComponent<CoastalPresentation>()) bird.TitlePose();
            else bird.Step(dt, stick, TonbiInput.Dive, playing, ti);
            lockDist = ti.valid ? Vector3.Distance(ti.pos, bird.transform.position) : 1e9f;

            Vector3 sunDir = sun ? -sun.transform.forward : new Vector3(-0.45f, 0.62f, 0.45f).normalized;
            float prog = Mathf.Min(1, elapsed / 110f);
            foreach (var h in humans) h.Tick(dt, bird, playing, prog, sunDir, TonbiInput.Dive, lockDist, h == lockTarget, OnSwing);

            if (playing) CheckGrabs();
            cam.UpdateCamera(rdt, bird, this);
        }

        void UpdateLock()
        {
            Vector3 f = BirdController.Forward(bird.yaw, bird.pitch), bp = bird.transform.position;
            HumanAI best = null; float bs = 1e9f;
            foreach (var h in humans)
            {
                if (!h.HasFood) continue;
                Vector3 d = h.FoodPos - bp; float dist = d.magnitude; if (dist > 170 || dist < 1) continue;
                float dot = Vector3.Dot(d, f) / dist; if (dot < 0.5f) continue;
                float sc = dist * (2.3f - dot); if (sc < bs) { bs = sc; best = h; }
            }
            bool keep = false;
            if (lockTarget && lockTarget.HasFood)
            {
                Vector3 d = lockTarget.FoodPos - bp; float dist = d.magnitude, dot = Vector3.Dot(d, f) / Mathf.Max(dist, 0.01f);
                if (dot > 0.3f && dist < 180 && (best == null || dist * (2.3f - dot) < bs * 1.35f)) keep = true;
            }
            if (!keep) lockTarget = best;
        }

        void CheckGrabs()
        {
            Vector3 a = bird.prevPos, b = bird.transform.position;
            foreach (var h in humans)
            {
                if (!h.HasFood) continue;
                if (SegDist(a, b, h.FoodPos) < 3.2f)
                {
                    if (h.state == HState.Guard) { if (bird.invuln <= 0) { Hit(h); break; } }
                    else Grab(h);
                }
            }
        }
        static float SegDist(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a; float l2 = Mathf.Max(ab.sqrMagnitude, 1e-6f); float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return Vector3.Distance(a + ab * t, p);
        }

        void Grab(HumanAI h)
        {
            var f = Foods[h.foodIndex]; bool clutch = h.state == HState.Dodge;
            float aw = h.awareness; string tag = ""; int sneak = 0;
            if (!clutch)
            {
                bool behind = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(bird.transform.position.x - h.transform.position.x, bird.transform.position.z - h.transform.position.z) * Mathf.Rad2Deg, h.Yaw * Mathf.Rad2Deg)) > 109f;
                if (aw < 0.2f) { sneak = 300; tag = " 気づかれず！"; stealthCount++; } else if (aw < 0.5f) { sneak = 120; tag = " スキあり"; }
                if (sneak > 0 && behind) { sneak += 80; tag += " 背後"; }
                if (sneak > 0 && h.act != HAct.Walk) { sneak += 60; tag += " " + HumanAI.ActJp[(int)h.act]; }
            }
            combo = (elapsed - lastGrab < 7) ? Mathf.Min(8, combo + 1) : 1; lastGrab = elapsed; maxCombo = Mathf.Max(maxCombo, combo);
            float dropH = Mathf.Max(0, bird.diveStartY - bird.transform.position.y);
            int bonus = (bird.diving && dropH > 45) ? Mathf.Min(300, Mathf.FloorToInt(dropH * 2)) : 0;
            int gain = (f.pts + Mathf.FloorToInt(bird.v * 2) + bonus) * combo + (clutch ? 200 : 0) + sneak;
            heat += 1f; score += gain; count++; time = Mathf.Min(99, time + 2);
            bird.vy = Mathf.Max(bird.vy, 6); bird.v *= 0.92f;
            cutName = f.name; cutColor = f.color; cutT = 1.5f; cutIcon = Snacks.Keys[h.foodIndex]; haul.Add(cutIcon);
            cutSub = "+" + gain + (clutch ? " 必死に守ったのに！" : "") + tag + (bonus > 0 ? " 超急降下" : "") + (combo > 1 ? " ×" + combo : "");
            TakeFood(h); h.Stun(); cam.OnSnatch(h, bird);
            TonbiAudio.Play(2); var presentation = GetComponent<CoastalPresentation>(); if (presentation) presentation.Capture(f.color, false, cutIcon);
        }

        /// <summary>Called by FishSchool when the talons close on a fish. air = caught while leaping (bonus).</summary>
        public void CatchFish(string fishName, int pts, Color color, bool air, Vector3 at)
        {
            combo = (elapsed - lastGrab < 7) ? Mathf.Min(8, combo + 1) : 1; lastGrab = elapsed; maxCombo = Mathf.Max(maxCombo, combo);
            float dropH = Mathf.Max(0, bird.diveStartY - bird.transform.position.y);
            int bonus = (bird.diving && dropH > 30) ? Mathf.Min(250, Mathf.FloorToInt(dropH * 2)) : 0;
            int gain = (pts + Mathf.FloorToInt(bird.v * 1.5f) + bonus + (air ? 150 : 0)) * combo;
            score += gain; count++; fishCount++; time = Mathf.Min(99, time + 2);
            bird.vy = Mathf.Max(bird.vy, 7); bird.v *= 0.93f;
            cutName = fishName; cutColor = color; cutT = 1.4f; cutIcon = "Fish"; haul.Add(cutIcon);
            cutSub = "+" + gain + (air ? " 空中キャッチ！" : " 水面ゲット") + (bonus > 0 ? " 超急降下" : "") + (combo > 1 ? " ×" + combo : "");
            cam.Shake(0.3f);
            TonbiAudio.Play(2); var presentation = GetComponent<CoastalPresentation>(); if (presentation) presentation.Capture(color, true);
        }

        public int wildCount;
        /// <summary>Called by NatureLife for meadow prey and shoal fish.</summary>
        public void CatchWild(string preyName, int pts, Color color, string note)
        {
            combo = (elapsed - lastGrab < 7) ? Mathf.Min(8, combo + 1) : 1; lastGrab = elapsed; maxCombo = Mathf.Max(maxCombo, combo);
            int gain = (pts + Mathf.FloorToInt(bird.v)) * combo;
            score += gain; count++; wildCount++; time = Mathf.Min(99, time + 2);
            bird.vy = Mathf.Max(bird.vy, 8); bird.v *= 0.93f;
            cutName = preyName; cutColor = color; cutT = 1.4f; cutIcon = preyName == "ノネズミ" ? "Mouse" : preyName == "ガ" ? "Moth" : "Fish"; haul.Add(cutIcon); cutSub = "+" + gain + note + (combo > 1 ? " ×" + combo : "");
            cam.Shake(0.3f);
            TonbiAudio.Play(2); var presentation = GetComponent<CoastalPresentation>(); if (presentation) presentation.Capture(color, true);
        }

        /// <summary>A rival crow snatched this person's snack before the kite could.</summary>
        public void CrowTakes(HumanAI h)
        {
            if (!h.HasFood) return; TakeFood(h); h.respawnT = 9f; if (lockTarget == h) lockTarget = null;
            Toast("カラスに横取りされた！", "先に狙わないと取られるぞ");
        }
        public void RivalEvent(string title, int pts, Color color)
        {
            combo = (elapsed - lastGrab < 7) ? Mathf.Min(8, combo + 1) : 1; lastGrab = elapsed; maxCombo = Mathf.Max(maxCombo, combo);
            int gain = pts * combo; score += gain; time = Mathf.Min(99, time + 2);
            cutName = title; cutColor = color; cutT = 1.4f; cutIcon = null; cutSub = "+" + gain + (combo > 1 ? " ×" + combo : ""); TonbiAudio.Play(2);
        }

        void OnSwing(HumanAI h) { Hit(h); Toast("反撃された！", "気づかれた人には近づかない"); }
        void Hit(HumanAI h) { HitBird("はたかれた！", "「!!」の人は狙わない"); }
        public void HitBird(string t, string s)
        {
            TonbiAudio.Play(3);
            bird.hp--; bird.invuln = 1.6f; bird.v = Mathf.Max(18, bird.v * 0.45f); bird.pitch = 0.7f; bird.vy = 10; combo = 0;
            Toast(t, s); cam.Shake(0.7f);
            if (bird.hp <= 0) EndGame();
        }
        public void Toast(string t, string s) { toast = t; toastSub = s; toastT = 1.1f; }
        void EndGame() { if (!playing) return; playing = false; endedAt = Time.unscaledTime; TonbiAudio.Play(8); if (score > best) { best = score; PlayerPrefs.SetInt("tonbi_best", best); } }
    }
}
