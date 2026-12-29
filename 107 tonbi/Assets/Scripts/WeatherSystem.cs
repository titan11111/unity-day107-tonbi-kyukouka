using UnityEngine;

namespace Tonbi
{
    /// <summary>
    /// Weather = difficulty. Static values are read by HumanAI (vision / noise / shadow) and BirdController (wind drift).
    /// sunny: baseline. cloudy: shadows weak. windy: noise masked but the bird is pushed around. rain: umbrellas (can't see upward), low vis + noise.
    /// (Numbers are approximations of the web prototype - tune in the inspector table below.)
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance;
        public static float Vis = 1, Noise = 1, Shadow = 1, Rain, Wind, WindDir, Dark;
        public static string Label = "☀ 晴れ";
        public static Vector3 WindVec => new Vector3(Mathf.Sin(WindDir), 0, Mathf.Cos(WindDir)) * Wind;

        [System.Serializable]
        public struct W { public string name; public float vis, noise, shadow, rain, wind, dark, fogNear, fogFar, sunI, ambI; public Color fog; }
        public W[] table = {
            new W{ name="☀ 晴れ",  vis=1f,   noise=1f,   shadow=1f,  rain=0, wind=0.5f, dark=0f,   fogNear=260, fogFar=1600, sunI=1.2f, ambI=1f,   fog=new Color(.8f,.9f,.95f) },
            new W{ name="☁ 曇り",  vis=0.95f,noise=1f,   shadow=0.2f,rain=0, wind=2f,   dark=0.35f,fogNear=200, fogFar=1100, sunI=0.7f, ambI=0.95f,fog=new Color(.72f,.77f,.82f) },
            new W{ name="🌬 強風", vis=1f,   noise=0.65f,shadow=1f,  rain=0, wind=8f,   dark=0.1f, fogNear=240, fogFar=1400, sunI=1.1f, ambI=1f,   fog=new Color(.78f,.88f,.93f) },
            new W{ name="☔ 雨",    vis=0.7f, noise=0.55f,shadow=0.1f,rain=1, wind=3f,   dark=0.75f,fogNear=90,  fogFar=620,  sunI=0.45f,ambI=0.8f, fog=new Color(.45f,.52f,.58f) } };
        public Light sun; public int current; ParticleSystem rain; float t, next = 35, windBase;
        int stateIdx;

        void Awake() { Instance = this; BuildRain(); }

        void BuildRain()
        {
            var go = new GameObject("Rain"); rain = go.AddComponent<ParticleSystem>();
            var main = rain.main; main.loop = true; main.startLifetime = 0.9f; main.startSpeed = 0; main.maxParticles = 1500; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSize = 0.06f; main.startColor = new Color(.85f, .9f, 1f, .5f);
            var sh = rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(70, 1, 70);
            var vel = rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.y = new ParticleSystem.MinMaxCurve(-55f);
            var em = rain.emission; em.rateOverTime = 0;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 6; r.velocityScale = 0.04f;
            r.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        void Update()
        {
            var gm = GameManager.Instance; float dt = gm ? gm.SimDt : Time.deltaTime; bool live = gm && gm.playing;
            if (live)
            {
                t += dt;
                if (t >= next)
                {
                    t = 0; next = Random.Range(25f, 45f); float prog = Mathf.Min(1, gm.elapsed / 90f);
                    float r = Random.value; int n = r < 0.3f ? 0 : r < 0.5f + 0.1f * prog ? 1 : r < 0.75f ? 2 : 3;
                    if (n == stateIdx) n = (n + 1) % table.Length; stateIdx = n;
                }
            }
            else { stateIdx = 0; t = 0; }
            var w = table[stateIdx]; float k = Mathf.Min(1, dt * 0.7f + 0.002f);
            Vis += (w.vis - Vis) * k; Noise += (w.noise - Noise) * k; Shadow += (w.shadow - Shadow) * k; Rain += (w.rain - Rain) * k; Dark += (w.dark - Dark) * k;
            windBase += (w.wind - windBase) * k; Wind = windBase * (0.75f + 0.25f * Mathf.Sin(Time.time * 0.6f)); WindDir += dt * 0.03f; Label = w.name;
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, w.fog, k); RenderSettings.fogStartDistance += (w.fogNear - RenderSettings.fogStartDistance) * k; RenderSettings.fogEndDistance += (w.fogFar - RenderSettings.fogEndDistance) * k;
            if (sun) sun.intensity += (w.sunI - sun.intensity) * k;
            if (Camera.main) { Camera.main.backgroundColor = Color.Lerp(Camera.main.backgroundColor, Color.Lerp(new Color(.56f, .83f, .93f), w.fog * 0.85f, Mathf.Clamp01(w.dark * 1.2f)), k); rain.transform.position = Camera.main.transform.position + Vector3.up * 28; }
            var em = rain.emission; em.rateOverTime = 1100f * Rain;
        }
    }
}
