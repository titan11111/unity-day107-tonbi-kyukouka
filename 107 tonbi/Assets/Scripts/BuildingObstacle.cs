using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>Box building (cube primitive, scale = size, pivot centre). The roof is perchable; walls knock the bird back.</summary>
    public class BuildingObstacle : MonoBehaviour
    {
        public static readonly List<BuildingObstacle> All = new List<BuildingObstacle>();
        [HideInInspector] public float cx, cz, hw, hd, roof;
        /// <summary>The visible roof walking surface: the parapet slab drawn by CoastalEnvironment.MakeBuilding sits 0.8 m above 'roof'.</summary>
        public const float ParapetH = 0.8f;
        public float parapet = ParapetH;
        public float top { get { return roof + parapet; } }
        void OnEnable() { Refresh(); All.Add(this); }
        void OnDisable() { All.Remove(this); }
        public void Refresh() { var p = transform.position; var s = transform.lossyScale; cx = p.x; cz = p.z; hw = s.x * 0.5f; hd = s.z * 0.5f; roof = p.y + s.y * 0.5f; }
    }

}
