using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>
    /// Drives the seamless skinned people: HumanRig turns simple pivots, and the bones copy them.
    /// Also swaps the calm and angry faces.
    /// </summary>
    public class CuteSkin : MonoBehaviour
    {
        struct Link { public Transform pivot, bone; public Quaternion offset; }
        readonly List<Link> links = new List<Link>();
        HumanRig rig; GameObject calm, angry; HumanAI ai;

        public bool Bind(HumanRig r, Transform inst)
        {
            rig = r; ai = GetComponent<HumanAI>();
            var model = r.root;
            var all = new Dictionary<string, Transform>();
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) all[t.name] = t;
            foreach (var n in new[] { "head", "armR", "foreR", "handR", "armL", "foreL", "thighR", "shinR", "thighL", "shinL", "FaceCalm", "FaceAngry" })
                if (!all.ContainsKey(n)) { Debug.LogError("[Tonbi] person part " + n); return false; }
            calm = all["FaceCalm"].gameObject; angry = all["FaceAngry"].gameObject; angry.SetActive(false);

            // "left" is whichever side sits on the model's -X
            string l = model.InverseTransformPoint(all["armL"].position).x < model.InverseTransformPoint(all["armR"].position).x ? "L" : "R";
            string o = l == "L" ? "R" : "L";
            r.head = Add(all["head"], inst, model, 0f);
            r.armLU = Add(all["arm" + l], inst, model, 18f); r.armLF = Add(all["fore" + l], r.armLU, model, 18f);
            r.armRU = Add(all["arm" + o], inst, model, -18f); r.armRF = Add(all["fore" + o], r.armRU, model, -18f);   // the A pose hangs closer to the body
            r.legL = Add(all["thigh" + l], inst, model, 0f); r.shinL = Add(all["shin" + l], r.legL, model, 0f);
            r.legR = Add(all["thigh" + o], inst, model, 0f); r.shinR = Add(all["shin" + o], r.legR, model, 0f);
            r.pony = null; r.restArm = 3f;
            Sync();
            if (r.handR)   // the snack moves to the new right hand
            {
                var hand = all["hand" + o];
                r.handR.SetParent(r.armRF, false);
                r.handR.position = hand.position + model.forward * .2f * model.lossyScale.y;
            }
            return true;
        }

        Transform Add(Transform bone, Transform parent, Transform model, float roll)
        {
            var p = new GameObject("j_" + bone.name).transform;
            p.SetParent(parent, false); p.position = bone.position; p.rotation = model.rotation;
            links.Add(new Link { pivot = p, bone = bone, offset = Quaternion.Euler(0f, 0f, roll) * Quaternion.Inverse(model.rotation) * bone.rotation });
            return p;
        }

        public void Sync()
        {
            foreach (var k in links) k.bone.rotation = k.pivot.rotation * k.offset;   // parents were added first
            int e = rig.reactionKind;
            bool mad = e >= 0 ? e == 0 || e == 1 || e == 4 : ai && ai.state == HState.Stun && rig.stunAge >= HumanAI.LookUpT;
            if (angry.activeSelf != mad) { angry.SetActive(mad); calm.SetActive(!mad); }
        }
        void LateUpdate() { if (rig) Sync(); }
    }
}
