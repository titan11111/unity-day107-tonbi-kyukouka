using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>Runtime life on and above the coast road: traffic that brakes for tourists, tourists walking on the roadway, and rival crows that steal snacks.</summary>
    public class RoadLife : MonoBehaviour
    {
        public static RoadLife Instance;
        public const float LaneA = 176f, LaneB = 196f;
        readonly List<RivalCrow> crows = new List<RivalCrow>();
        Transform root;

        void Start()
        {
            Instance = this; root = new GameObject("Road Life").transform;
            var rng = new System.Random(1071);
            CarFactory.Kind[] kinds = { CarFactory.Kind.Sedan, CarFactory.Kind.Suv, CarFactory.Kind.Compact, CarFactory.Kind.Van };
            for (int i = 0; i < 12; i++)
            {
                bool a = i % 2 == 0; var kind = kinds[rng.Next(kinds.Length)]; Color paint = CarFactory.Paints[rng.Next(CarFactory.Paints.Length)];
                var go = CarFactory.Make("Car" + i, root, kind, paint);
                var car = go.AddComponent<RoadCar>(); car.dir = a ? 1 : -1; car.speed = 8f + (float)rng.NextDouble() * 6f; car.cruise = car.speed;
                go.transform.position = new Vector3(-420f + i * 76f + (float)rng.NextDouble() * 30f, 0f, a ? LaneA : LaneB);
            }
            for (int i = 0; i < 5; i++)                                   // parked at the kerb
            {
                var go = CarFactory.Make("Parked" + i, root, kinds[rng.Next(kinds.Length)], CarFactory.Paints[rng.Next(CarFactory.Paints.Length)]);
                go.transform.position = new Vector3(40f + i * 38f + (float)rng.NextDouble() * 10f, 0f, 167.5f); go.transform.rotation = Quaternion.Euler(0, 90, 0);
            }
            for (int i = 0; i < 10; i++)                                  // tourists walking on the roadway
            {
                var ai = HumanFactory.Create(root, i % 2 == 0, 500 + i, false, 1f);
                var go = ai.gameObject; if (ai.foodAnchor) { var fr = ai.foodAnchor.GetComponent<Renderer>(); if (fr) fr.material.color = GameManager.Foods[i % GameManager.Foods.Length].color; }
                Destroy(ai); go.name = "Tourist" + i;
                var rig = go.GetComponent<HumanRig>(); rig.autoAnimate = true;
                var w = go.AddComponent<RoadWalker>(); w.home = new Vector3(60f + (float)rng.NextDouble() * 160f, 0f, 168f + (float)rng.NextDouble() * 36f);
                w.speed = 1.2f + (float)rng.NextDouble() * .7f; go.transform.position = w.home;
            }
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Rival crow" + i); go.transform.SetParent(root, false);
                var c = go.AddComponent<RivalCrow>(); c.slot = i; crows.Add(c);
            }
        }

        public void ResetRivals() { foreach (var c in crows) if (c) c.Reset(); }
    }

    public class RoadWalker : MonoBehaviour
    {
        public static readonly List<RoadWalker> All = new List<RoadWalker>();
        public Vector3 home; public float speed = 1.5f;
        Vector3 target; float wait, yaw;
        void OnEnable() { All.Add(this); } void OnDisable() { All.Remove(this); }
        void Start() { Pick(); }
        void Pick() { target = new Vector3(Mathf.Clamp(transform.position.x + Random.Range(-45f, 45f), 30f, 260f), 0f, Random.Range(166f, 206f)); wait = Random.value < .3f ? Random.Range(1f, 3f) : 0f; }
        void Update()
        {
            float dt = Time.deltaTime; Vector3 p = transform.position; Vector3 d = target - p; d.y = 0f;
            if (wait > 0f) { wait -= dt; return; }
            if (d.magnitude < .6f) { Pick(); return; }
            Vector3 dir = d.normalized; p += dir * speed * dt; p.y = 0f; transform.position = p;
            float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; yaw = Mathf.LerpAngle(yaw, want, Mathf.Min(1f, dt * 6f)); transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }

    public class RoadCar : MonoBehaviour
    {
        public float dir = 1f, speed = 10f, cruise = 10f; float t;
        void Start() { transform.rotation = Quaternion.Euler(0, dir > 0 ? 90 : -90, 0); t = Random.value * 6f; }
        void Update()
        {
            float dt = Time.deltaTime; Vector3 p = transform.position; bool brake = false;
            foreach (var w in RoadWalker.All)
            {
                Vector3 q = w.transform.position; float ahead = (q.x - p.x) * dir, side = Mathf.Abs(q.z - p.z);
                if (ahead > 0f && ahead < 14f && side < 2.6f) { brake = true; break; }
            }
            speed = Mathf.MoveTowards(speed, brake ? 0f : cruise, (brake ? 14f : 4f) * dt);
            p.x += dir * speed * dt; if (p.x > 520f) p.x = -520f; if (p.x < -520f) p.x = 520f;
            t += dt; p.y = Mathf.Sin(t * 9f) * .008f * Mathf.Clamp01(speed / 6f);
            transform.position = p;
        }
    }

    /// <summary>Rival crow: circles the beach, dives on snacks (stealing them from tourists before the player does), harasses the kite, and can be robbed in turn.</summary>
    public class RivalCrow : MonoBehaviour
    {
        public int slot;
        enum S { Cruise, Hunt, Flee }
        S st = S.Cruise; HawkModel hm; Vector3 fwd = Vector3.forward, pos; float speed = 16f, t, huntCd, peckCd, fleeT, roll, flapT; HumanAI prey; Transform loot; bool carry; Vector3 fleeTo;
        float phase; Vector3 center;

        void Start()
        {
            hm = gameObject.AddComponent<HawkModel>(); hm.Build(HawkPalette.Crow()); transform.localScale = Vector3.one * .62f;
            Reset();
        }
        public void Reset()
        {
            phase = slot * Mathf.PI + Random.value; center = new Vector3(40f + slot * 90f, 0f, 70f);
            pos = center + new Vector3(Mathf.Cos(phase) * 80f, 38f + slot * 10f, Mathf.Sin(phase) * 60f); st = S.Cruise; carry = false; prey = null;
            huntCd = 8f + slot * 7f; peckCd = 12f; fwd = Vector3.forward; if (loot) loot.gameObject.SetActive(false);
            transform.position = pos;
        }

        void Update()
        {
            var gm = GameManager.Instance; if (gm == null || hm == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f); t += dt; bool live = gm.playing;
            huntCd -= dt; peckCd -= dt;
            Vector3 target; float want = 16f; bool diving = false; flapT -= dt;

            if (st == S.Cruise)
            {
                float a = phase + t * .16f * (slot == 0 ? 1f : -1f);
                target = center + new Vector3(Mathf.Cos(a) * 90f, 40f + slot * 12f + Mathf.Sin(t * .5f) * 6f, Mathf.Sin(a) * 62f);
                if (live && huntCd <= 0f && (prey = PickPrey(gm)) != null) st = S.Hunt;
            }
            else if (st == S.Hunt)
            {
                if (prey == null || !prey.HasFood || !live) { st = S.Cruise; huntCd = 6f; target = pos + fwd * 20f; }
                else
                {
                    target = prey.FoodPos; want = 26f; diving = pos.y > target.y + 6f;
                    if (Vector3.Distance(pos, target) < 2.4f) Steal(gm);
                }
            }
            else
            {
                fleeT -= dt; target = fleeTo; want = 20f; if (fleeT <= 0f) { st = S.Cruise; huntCd = 14f + Random.value * 8f; carry = false; if (loot) loot.gameObject.SetActive(false); }
            }
            if (st == S.Cruise || st == S.Flee) target.y = Mathf.Max(target.y, 22f);
            if (st == S.Cruise && live) AvoidAndPeck(gm, ref target);

            // steering
            Vector3 desired = (target - pos).normalized; Vector3 old = fwd;
            fwd = Vector3.RotateTowards(fwd, desired, (st == S.Hunt ? 2.4f : 1.2f) * dt, 0f).normalized;
            speed = Mathf.MoveTowards(speed, want, 8f * dt);
            pos += fwd * speed * dt; if (pos.y < 3f) pos.y = 3f;
            float turn = Vector3.SignedAngle(old, fwd, Vector3.up) / Mathf.Max(dt, .001f);
            roll = Mathf.Lerp(roll, Mathf.Clamp(-turn * .012f, -.7f, .7f), Mathf.Min(1f, dt * 4f));
            transform.position = pos; transform.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(0, 0, roll * Mathf.Rad2Deg);
            if (flapT < -2.2f) flapT = .55f;
            hm.diveSpeed01 = diving ? Mathf.InverseLerp(16, 28, speed) : 0f; hm.carrying = carry;
            hm.Pose(dt, 0f, diving, roll, (st == S.Flee || flapT > 0f) ? .5f : 0f, false);
        }

        HumanAI PickPrey(GameManager gm)
        {
            HumanAI best = null; float bd = 1e9f;
            foreach (var h in gm.humans)
            {
                if (!h.HasFood || h.state == HState.Stun || h.state == HState.Guard) continue;
                float d = Vector3.Distance(h.transform.position, pos); if (d < bd && d < 230f) { bd = d; best = h; }
            }
            return best;
        }

        void Steal(GameManager gm)
        {
            if (prey != null) gm.CrowTakes(prey);
            prey = null; carry = true; st = S.Flee; fleeT = 9f;
            Vector3 away = new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, .2f)).normalized;
            fleeTo = pos + away * 160f + Vector3.up * 40f; fleeTo.z = Mathf.Min(fleeTo.z, 130f);
            if (hm.FootAnchor)
            {
                if (!loot) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); loot = g.transform; loot.SetParent(hm.FootAnchor, false); loot.localScale = Vector3.one * .3f; }
                loot.gameObject.SetActive(true);
            }
        }

        void AvoidAndPeck(GameManager gm, ref Vector3 target)
        {
            var b = gm.bird; if (b == null) return;
            Vector3 bp = b.transform.position; float d = Vector3.Distance(bp, pos);
            if (d < 40f && peckCd <= 0f) target = bp;                    // mobbing run
            if (d < 4.2f && peckCd <= 0f && b.invuln <= 0f && !b.Standing) { peckCd = 14f; gm.HitBird("カラスに突かれた！", "ライバルのカラスに注意"); }
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance; if (gm == null || !gm.playing || !carry || st != S.Flee) return;
            Vector3 talon = gm.bird.transform.position - Vector3.up * 1.1f;
            if (Vector3.Distance(talon, pos) < 4.2f && gm.bird.invuln <= 0f)
            {
                gm.RivalEvent("カラスから奪い返した！", 260, new Color(.9f, .85f, .4f)); carry = false; if (loot) loot.gameObject.SetActive(false); fleeT = 1.5f; huntCd = 20f;
            }
        }
    }
}
