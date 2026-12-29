using UnityEngine;
namespace Tonbi
{
    public class HumanRig : MonoBehaviour
    {
        public Transform root, armLU, armLF, armRU, armRF, legL, legR, head, pony, handR;
        public Transform shinL, shinR;          // knees (swimsuit models)
        public bool female, autoAnimate;
        public int reactionKind = -1;               // >= 0: ending-theatre pose
        public float restArm = 8f;
        float phase, t, speedSm; Vector3 last; bool init;
        public float stunAge;                   // seconds since the snack was taken
        public bool holdUmbrella;

        void Update() { if (!autoAnimate) return; var ai = GetComponent<HumanAI>(); Animate(Time.deltaTime, ai ? ai.state : HState.Walk, ai ? ai.act : HAct.Walk); }

        static void Rot(Transform tr, float x, float y, float z) { if (tr) tr.localRotation = Quaternion.Euler(x, y, z); }

        public void Animate(float dt, HState st, HAct act)
        {
            if (dt <= 1e-5f || root == null) return;
            Vector3 pos = transform.position;
            if (!init) { last = pos; init = true; }
            float spd = new Vector2(pos.x - last.x, pos.z - last.z).magnitude / dt; last = pos;
            speedSm += (spd - speedSm) * Mathf.Min(1f, dt * 8f);
            float mv = Mathf.Clamp01(speedSm / 1.4f);
            phase += dt * Mathf.Lerp(2f, 7f, mv);
            t += dt;
            float sw = Mathf.Sin(phase) * mv;

            float lL = sw * 30f, lR = -sw * 30f;
            float auL = -sw * 26f, auR = sw * 26f, afL = -8f - 12f * mv, afR = -8f - 12f * mv;
            float zL = -restArm, zR = restArm;
            float hx = 0f, rootY = Mathf.Sin(t * 2f) * 0.004f, rootRx = 0f, rootRy = female ? sw * 7f : sw * 3f;

            stunAge = st == HState.Stun ? stunAge + dt : 0f;

            if (reactionKind >= 0)
            {
                lL = lR = 0f; auL = auR = 0f; afL = afR = -5f; rootRy = 0f;
                switch (reactionKind)
                {
                    case 0: // 悔しがり: fists up, stomping
                        auL = -150f + Mathf.Sin(t * 12f) * 18f; auR = -150f - Mathf.Sin(t * 12f) * 18f; afL = afR = -40f;
                        lL = Mathf.Sin(t * 10f) * 22f; lR = -lL; hx = 10f; rootY = Mathf.Abs(Mathf.Sin(t * 10f)) * 0.05f; break;
                    case 1: // 号泣
                        auL = auR = -60f; afL = afR = -140f; hx = 30f + Mathf.Sin(t * 18f) * 4f; rootY = Mathf.Sin(t * 18f) * 0.01f; rootRx = 8f; break;
                    case 2: // へたり込み
                        lL = lR = -85f; auL = auR = 10f; hx = 35f; rootY = -0.5f; rootRx = 6f; break;
                    case 3: // あぜん
                        zL = -22f; zR = 22f; hx = -14f; rootY = Mathf.Sin(t * 30f) * 0.005f; break;
                    case 4: // 怒って指さし
                        auR = -100f + Mathf.Sin(t * 6f) * 8f; afR = -4f; auL = -20f; afL = -90f; rootRy = Mathf.Sin(t * 5f) * 5f; hx = -6f; break;
                    default: // 大笑い
                        auL = auR = -30f; afL = afR = -70f; rootRx = Mathf.Sin(t * 14f) * 8f; hx = -20f; rootY = Mathf.Abs(Mathf.Sin(t * 14f)) * 0.03f; break;
                }
            }
            else if (st == HState.Walk)
            {
                if (act == HAct.Eat) { auR = -35f; afR = -115f + 8f * Mathf.Sin(t * 5f); hx = 5f; }
                else if (act == HAct.Sea) { zL = -26f; zR = 26f; afL = afR = -45f; auL = auR = 0f; hx = -8f; }
                else if (act == HAct.Phone) { auL = auR = -40f; afL = afR = -95f; hx = 25f; zL = zR = 0f; }
            }
            else if (st == HState.Dodge) { auL = auR = -165f; afL = afR = -10f; lL = 18f; lR = -18f; }
            else if (st == HState.Guard) { auR = -150f + 40f * Mathf.Sin(t * 14f); afR = -30f; auL = -60f; afL = -90f; hx = -5f; }
            else if (st == HState.Stun)
            {
                if (stunAge < HumanAI.LookHandT) { auR = -30f; afR = -85f; auL = -8f; afL = -10f; hx = 22f; }                    // stares at the empty hand
                else if (stunAge < HumanAI.LookUpT) { auR = -12f; afR = -30f; auL = -12f; afL = -30f; zL = -16f; zR = 16f; hx = -15f; rootRx = -6f; }  // looks up at the kite
                else { auR = -55f + Mathf.Sin(t * 15f) * 16f; afR = -95f - Mathf.Sin(t * 15f) * 20f; hx = -8f; rootRx = 12f; }       // shakes a fist and chases
            }
            if (holdUmbrella && st != HState.Stun) { auL = -35f; afL = -95f; }

            Rot(legL, lL, 0f, 0f); Rot(legR, lR, 0f, 0f);
            float c = Mathf.Cos(phase), kL = Mathf.Max(0f, -c) * 48f * mv + 3f, kR = Mathf.Max(0f, c) * 48f * mv + 3f;   // knee folds while the leg swings forward
            if (reactionKind == 2) kL = kR = 80f; else if (st == HState.Dodge) kL = kR = 32f; else if (reactionKind >= 0) kL = kR = 8f;
            Rot(shinL, kL, 0f, 0f); Rot(shinR, kR, 0f, 0f);
            Rot(armLU, auL, 0f, zL); Rot(armRU, auR, 0f, zR);
            Rot(armLF, afL, 0f, 0f); Rot(armRF, afR, 0f, 0f);
            Rot(head, hx, 0f, 0f);
            Rot(root, rootRx, rootRy, 0f);
            Vector3 lp = root.localPosition; lp.y = rootY; root.localPosition = lp;
            if (pony) pony.localRotation = Quaternion.Euler(-12f - 14f * mv * Mathf.Abs(Mathf.Sin(phase)) + Mathf.Sin(t * 3f) * 3f, Mathf.Sin(phase * 0.5f) * 10f * mv, 0f);
            var skin = GetComponent<CuteSkin>(); if (skin) skin.Sync();
        }
    }

}
