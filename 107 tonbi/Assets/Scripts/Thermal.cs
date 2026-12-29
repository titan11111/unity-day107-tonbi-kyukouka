using UnityEngine;

namespace Tonbi
{
    /// <summary>Thermal columns (Pilotwings-style soaring). Add this component to a GameObject; radius default 26 m.</summary>
    public class Thermal : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<Thermal> All = new System.Collections.Generic.List<Thermal>();
        public float radius = 26f, height = 110f;
        void OnEnable() { All.Add(this); } void OnDisable() { All.Remove(this); }
        public static float LiftAt(Vector3 p)
        {
            float best = 0;
            foreach (var t in All)
            {
                float r = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(t.transform.position.x, t.transform.position.z));
                if (r >= t.radius || p.y > t.height + 12) continue;
                float v = Mathf.Clamp01((1 - r / t.radius) * 1.8f);
                if (p.y > t.height) v *= Mathf.Clamp01(1 - (p.y - t.height) / 12f);
                best = Mathf.Max(best, v);
            }
            return best;
        }
    }
}
