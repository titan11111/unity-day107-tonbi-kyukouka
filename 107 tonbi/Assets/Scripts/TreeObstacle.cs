using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>Pine / palm tree trunk+canopy as a vertical cylinder: radius r, height h.</summary>
    public class TreeObstacle : MonoBehaviour
    {
        public static readonly List<TreeObstacle> All = new List<TreeObstacle>();
        public float r = 3.4f, h = 13f;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
    }
}
