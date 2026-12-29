using UnityEngine;

namespace Tonbi
{
    public enum HState { Walk, Alert, Guard, Dodge, Duck, Stun }
    public enum HAct { Walk, Eat, Sea, Phone }

    /// <summary>
    /// Stealth AI port. Awareness (0..1) rises from: eyes (vision cone), ears (flight noise), shadow passing over.
    /// Activities (eat / sea / phone) divide eye-sensitivity => openings. Earbuds ignore noise.
    /// 0.3+ "?" suspicious, 0.7+ "!" alert, 1.0 guard (and counter-attacks when the bird comes within 7 m).
    /// </summary>
    public class HumanAI : MonoBehaviour
    {
        [Header("Refs")] public Transform foodAnchor; public TextMesh badge; public GameObject umbrella;
        [Header("Config")] public float speed = 2f; public float height = 1f; public bool earbuds;
        public Vector2 xRange = new Vector2(-165, 165), zRange = new Vector2(12, 146);

        [Header("State (read only)")]
        public HState state = HState.Walk; public HAct act = HAct.Walk;
        public float awareness; public int foodIndex = -1; public float stateT, actT, walkT, respawnT, jump;
        public bool swung; float seaYaw; float yaw;

        public bool HasFood => foodIndex >= 0;
        public Vector3 FoodPos => foodAnchor ? foodAnchor.position : transform.position + Vector3.up * 1.2f;
        public static readonly string[] ActJp = { "", "食べ歩き中", "海に夢中", "スマホ中" };
        static readonly float[] ActMul = { 1f, 0.55f, 0.35f, 0.2f };

        public void Init(Vector3 pos) { transform.position = pos; yaw = Random.value * 6.28f; actT = Random.Range(2f, 6f); earbuds = Random.value < 0.25f; speed = Random.Range(1.5f, 2.6f); }

        public void Tick(float dt, BirdController bird, bool playing, float progress, Vector3 sunDir, bool diveLocked, float lockDist, bool isLocked, System.Action<HumanAI> onSwing)
        {
            Vector3 bp = bird.transform.position, gp = transform.position;
            float dx = bp.x - gp.x, dz = bp.z - gp.z, hd = Mathf.Sqrt(dx * dx + dz * dz), toB = Mathf.Atan2(dx, dz);

            if (!HasFood && state != HState.Stun) { respawnT -= dt; if (respawnT <= 0) { GameManager.Instance.GiveFood(this); awareness = 0; act = HAct.Walk; actT = Random.Range(2f, 5f); } }

            // ---- awareness ----
            if (playing && HasFood && state != HState.Stun)
            {
                float off = Mathf.Abs(Mathf.DeltaAngle(toB * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                float vis = off < 1.0f ? 1f : (off < 1.9f ? 0.25f : 0f);
                float elev = Mathf.Atan2(bp.y - 2.5f, Mathf.Max(hd, 1f));
                if (elev > 0.7f) vis *= 0.55f;               // people rarely look straight up
                vis *= WeatherSystem.Vis; if (WeatherSystem.Rain > 0.5f && elev > 0.45f) vis *= 0.3f;   // rain: umbrellas block the sky
                float mul = ActMul[(int)act];
                float d3 = Mathf.Sqrt(hd * hd + (bp.y - 2.5f) * (bp.y - 2.5f));
                float rate = vis * mul * Mathf.Clamp01(1 - d3 / 75f) * 1.15f;
                float noiseR = (8f + 0.4f * (bird.v - 16f) + (bird.diving ? 10f : 0f)) * WeatherSystem.Noise;
                if (!earbuds && d3 < noiseR) rate += (1 - d3 / noiseR) * (0.55f + 0.45f * mul);
                // shadow of the bird on the ground
                Vector2 sh = new Vector2(bp.x - sunDir.x / sunDir.y * bp.y, bp.z - sunDir.z / sunDir.y * bp.y);
                if (Vector2.Distance(sh, new Vector2(gp.x, gp.z)) < 2.4f && bp.y < 45 && WeatherSystem.Shadow > 0.5f) rate += 0.9f;
                rate *= 0.85f + 0.45f * progress;
                if (rate > 0.02f) awareness = Mathf.Min(1, awareness + rate * dt); else awareness = Mathf.Max(0, awareness - 0.3f * dt);
            }
            else if (state != HState.Guard) awareness = Mathf.Max(0, awareness - 0.5f * dt);

            // ---- reactions ----
            if ((state == HState.Walk || state == HState.Alert) && playing && HasFood && bird.diving && isLocked && lockDist < 18 && awareness > 0.55f && Random.value < dt * (2f + 2.5f * progress))
            { state = HState.Dodge; stateT = 0.85f; jump = 1; SetBadge("わっ", new Color(1, .6f, .2f)); }
            if (state == HState.Walk && playing && hd < 15 && bp.y < 15 && bird.v > 34 && awareness > 0.3f && Random.value < dt * 6) { state = HState.Duck; stateT = 0.9f; SetBadge(null, Color.white); }
            if (state == HState.Walk && awareness >= 0.7f) { state = HState.Alert; SetBadge("!", new Color(1, .7f, 0)); }
            if (state == HState.Alert && awareness >= 1f) { state = HState.Guard; stateT = 1.1f; swung = false; SetBadge("!!", Color.red); }
            if (state == HState.Alert && awareness < 0.45f) { state = HState.Walk; SetBadge(null, Color.white); }

            switch (state)
            {
                case HState.Walk:
                    actT -= dt;
                    if (actT <= 0)
                    {
                        float r = Random.value; act = r < 0.4f ? HAct.Walk : r < 0.58f ? HAct.Eat : r < 0.78f ? HAct.Sea : HAct.Phone;
                        actT = act == HAct.Walk ? Random.Range(2.5f, 5f) : Random.Range(3f, 6f);
                        if (act == HAct.Sea) seaYaw = Mathf.PI + Random.Range(-0.5f, 0.5f);   // sea is at -Z
                    }
                    bool sus = awareness > 0.3f;
                    if (act == HAct.Walk || sus)
                    {
                        walkT -= dt; if (walkT <= 0) { walkT = Random.Range(1.5f, 3.5f); yaw += Random.Range(-1.4f, 1.4f); }
                        float sp = speed * (sus ? 0.35f : 1f);
                        gp += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (sp * dt);
                        if (gp.x > xRange.y || gp.x < xRange.x || gp.z < zRange.x || gp.z > zRange.y) { yaw = Mathf.Atan2(-gp.x, 80 - gp.z); gp.x = Mathf.Clamp(gp.x, xRange.x, xRange.y); gp.z = Mathf.Clamp(gp.z, zRange.x, zRange.y); }
                    }
                    else if (act == HAct.Sea) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, seaYaw * Mathf.Rad2Deg, Mathf.Min(1, 3 * dt)) * Mathf.Deg2Rad;
                    if (sus) { yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, toB * Mathf.Rad2Deg, Mathf.Min(1, (0.8f + 2.5f * awareness) * dt)) * Mathf.Deg2Rad; SetBadge("?", new Color(.35f, .66f, .9f)); }
                    else SetBadge(null, Color.white);
                    break;
                case HState.Alert:
                    yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, toB * Mathf.Rad2Deg, Mathf.Min(1, 10 * dt)) * Mathf.Deg2Rad; break;
                case HState.Guard:
                    yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, toB * Mathf.Rad2Deg, Mathf.Min(1, 10 * dt)) * Mathf.Deg2Rad;
                    stateT -= dt;
                    if (playing && !swung && bird.invuln <= 0 && Mathf.Sqrt(hd * hd + (bp.y - 2.4f) * (bp.y - 2.4f)) < 7f) { swung = true; onSwing?.Invoke(this); stateT = 0.5f; }
                    if (stateT <= 0) { state = HState.Walk; awareness = 0.5f; act = HAct.Walk; actT = Random.Range(3f, 5f); SetBadge(null, Color.white); }
                    break;
                case HState.Dodge:
                    stateT -= dt; jump = Mathf.Max(0, jump - dt * 1.4f); gp.y = Mathf.Sin(jump * Mathf.PI) * 0.7f;
                    yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, toB * Mathf.Rad2Deg, Mathf.Min(1, 10 * dt)) * Mathf.Deg2Rad;
                    if (stateT <= 0) { state = HState.Walk; gp.y = 0; awareness = 0.6f; act = HAct.Walk; actT = Random.Range(3f, 5f); SetBadge(null, Color.white); }
                    break;
                case HState.Duck:
                    stateT -= dt; transform.localScale = new Vector3(1, Mathf.Lerp(transform.localScale.y, 0.82f, Mathf.Min(1, 10 * dt)), 1) * height;
                    if (stateT <= 0) { state = HState.Walk; transform.localScale = Vector3.one * height; }
                    break;
                case HState.Stun:
                    stateT -= dt; jump = Mathf.Max(0, jump - dt * 1.6f); gp.y = Mathf.Sin(jump * Mathf.PI) * 0.6f;
                    if (stateT < StunT - LookHandT) yaw = Mathf.LerpAngle(yaw * Mathf.Rad2Deg, toB * Mathf.Rad2Deg, Mathf.Min(1, 8 * dt)) * Mathf.Deg2Rad;
                    if (stateT < StunT - LookUpT)
                    {
                        gp += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * (2.2f * dt);
                        gp.x = Mathf.Clamp(gp.x, xRange.x, xRange.y); gp.z = Mathf.Clamp(gp.z, zRange.x, zRange.y);
                    }
                    if (stateT <= 0) { state = HState.Walk; gp.y = 0; act = HAct.Walk; actT = Random.Range(3f, 5f); SetBadge(null, Color.white); }
                    break;
            }
            transform.position = gp; transform.rotation = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            PoseUmbrella(dt, WeatherSystem.Rain > 0.5f);
            if (badge && badge.gameObject.activeSelf && Camera.main) badge.transform.rotation = Camera.main.transform.rotation;
        }

        public void Stun() { state = HState.Stun; stateT = StunT; jump = 0.35f; respawnT = Random.Range(2.5f, 5f); SetBadge("あっ", Color.yellow); }
        public void ResetHuman() { state = HState.Walk; awareness = 0; act = HAct.Walk; actT = Random.Range(2f, 5f); transform.localScale = Vector3.one * height; SetBadge(null, Color.white); }
        public float Yaw => yaw;
        public const float LookHandT = 0.9f, LookUpT = 1.7f, StunT = 3.4f;
        float umbY = -1f;

        /// <summary>Held beside the head in the left hand; dropped on the sand when the snack is snatched.</summary>
        public void PoseUmbrella(float dt, bool rain)
        {
            var rig = GetComponent<HumanRig>(); if (rig) rig.holdUmbrella = umbrella && rain;
            if (!umbrella) return;
            if (umbrella.activeSelf != rain) umbrella.SetActive(rain);
            var u = umbrella.transform; if (umbY < 0f) umbY = u.localPosition.y;
            bool drop = state == HState.Stun;
            Vector3 to = drop ? new Vector3(-1.5f, 0.55f, 0f) : new Vector3(-0.3f, umbY - 0.4f, 0.25f);
            u.localScale = new Vector3(0.65f, 1f, 0.65f);
            float k = drop ? Mathf.Min(1f, dt * 6f) : 1f;
            u.localPosition = Vector3.Lerp(u.localPosition, to, k);
            u.localRotation = Quaternion.Slerp(u.localRotation, drop ? Quaternion.Euler(0f, 0f, 112f) : Quaternion.identity, k);
        }

        void SetBadge(string t, Color c)
        {
            if (!badge) return;
            if (string.IsNullOrEmpty(t)) { if (badge.gameObject.activeSelf) badge.gameObject.SetActive(false); return; }
            if (!badge.gameObject.activeSelf) badge.gameObject.SetActive(true);
            badge.text = t; badge.color = c;
        }
    }
}
