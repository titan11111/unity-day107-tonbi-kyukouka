using UnityEngine;
namespace Tonbi
{
    public class SkyDome : MonoBehaviour
    {
        public static SkyDome Instance;
        [SerializeField] Material mat; Transform cam;

        public static SkyDome Create()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkyDome";
            if (Application.isPlaying) Object.Destroy(go.GetComponent<Collider>()); else Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 3600f;
            SkyDome d = go.AddComponent<SkyDome>();
            d.mat = new Material(TonbiMat.Sky());
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = d.mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            Instance = d;
            return d;
        }

        public void Apply(Color top, Color hor, Color bot, Vector3 sunDir, Color sunCol, float night)
        {
            if (mat == null) return;
            mat.SetColor("_Top", top); mat.SetColor("_Hor", hor); mat.SetColor("_Bot", bot);
            mat.SetVector("_SunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));
            mat.SetColor("_SunCol", sunCol); mat.SetFloat("_Night", night);
            Shader.SetGlobalColor("_TonbiHaze", Color.Lerp(hor, top, 0.12f)); Shader.SetGlobalFloat("_TonbiNight", night);
        }

        void Awake() { Instance = this; if (!mat) mat = GetComponent<Renderer>().sharedMaterial; }
        void LateUpdate()
        {
            if (cam == null && Camera.main) cam = Camera.main.transform;
            if (cam) transform.position = cam.position;
        }
    }

}
