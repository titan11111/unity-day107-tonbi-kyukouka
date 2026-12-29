#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tonbi.EditorTools
{
    /// <summary>Menu: Tonbi/Build Playable Scene. Creates a complete playable prototype scene from primitives (swap in real art later).</summary>
    public static class TonbiSceneBuilder
    {
        static int materialIndex;
        const string MaterialFolder = "Assets/Generated/TonbiMaterials";

        static Material Mat(Color c, float smooth = 0.1f)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var path = MaterialFolder + "/Material" + (materialIndex++).ToString("D4") + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.color = c;
            EditorUtility.SetDirty(m);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }
        static GameObject Prim(PrimitiveType t, string n, Transform parent, Vector3 lp, Vector3 ls, Color c)
        {
            var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(parent, false); g.transform.localPosition = lp; g.transform.localScale = ls;
            g.GetComponent<Renderer>().sharedMaterial = Mat(c); var col = g.GetComponent<Collider>(); if (col) Object.DestroyImmediate(col); return g;
        }

        [MenuItem("Tonbi/Build Playable Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool("Tonbi.BuildRequested", true);
                EditorApplication.isPlaying = false;
                EditorApplication.update -= BuildAfterPlay;
                EditorApplication.update += BuildAfterPlay;
                return;
            }
            SessionState.SetBool("Tonbi.BuildRequested", false);
            materialIndex = 0;
            System.IO.Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .7f, .78f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(.8f, .9f, .95f); RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 260; RenderSettings.fogEndDistance = 1600;

            var sunGo = new GameObject("Sun"); var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1, .95f, .82f); sun.intensity = 1.2f; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.LookRotation(new Vector3(0.45f, -0.62f, -0.45f)); // light travels toward (+x,-y,-z) => sunDir (-0.45,0.62,0.45)

            // world: sea at -Z, sand at +Z (same layout as the web prototype)
            var world = new GameObject("World").transform;
            var sea = Prim(PrimitiveType.Plane, "Sea", world, new Vector3(0, 0, -1500), new Vector3(400, 1, 300), new Color(.1f, .62f, .78f)); sea.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.1f, .62f, .78f), 0.85f);
            Prim(PrimitiveType.Plane, "Sand", world, new Vector3(0, 0, 250), new Vector3(400, 1, 50), new Color(.82f, .77f, .65f));
            Prim(PrimitiveType.Plane, "WetSand", world, new Vector3(0, 0.02f, 3), new Vector3(400, 1, 1.8f), new Color(.43f, .38f, .31f));
            Prim(PrimitiveType.Plane, "Road134", world, new Vector3(0, 0.05f, 186), new Vector3(400, 1, 4.4f), new Color(.35f, .36f, .38f));
            for (int i = 0; i < 26; i++)
            {
                var p = new GameObject("Parasol").transform; p.SetParent(world); p.position = new Vector3(Random.Range(-190, 190), 0, Random.Range(22, 140));
                Prim(PrimitiveType.Cylinder, "Pole", p, new Vector3(0, 1.6f, 0), new Vector3(.2f, 1.6f, .2f), Color.white);
                Prim(PrimitiveType.Sphere, "Top", p, new Vector3(0, 3.4f, 0), new Vector3(5f, 1.2f, 5f), Color.HSVToRGB(Random.value, .6f, 1f));
            }
            for (int i = 0; i < 40; i++) { var b = Prim(PrimitiveType.Cube, "Building", world, new Vector3(Random.Range(-520, 520), 0, Random.Range(214, 270)), new Vector3(Random.Range(20, 40), Random.Range(12, 40), Random.Range(14, 26)), Color.HSVToRGB(Random.value, .12f, .95f)); b.transform.position += Vector3.up * b.transform.localScale.y / 2; b.AddComponent<BuildingObstacle>(); }
            // beachfront hotels (perchable roofs) + lifeguard tower
            for (int i = 0; i < 9; i++) { float h = Random.Range(22, 58); var b = Prim(PrimitiveType.Cube, "Hotel", world, new Vector3(-300 + i * 75 + Random.Range(-12, 12), h / 2, Random.Range(198, 212)), new Vector3(Random.Range(24, 34), h, Random.Range(16, 22)), Color.HSVToRGB(Random.value, .08f, .93f)); b.AddComponent<BuildingObstacle>(); }
            { var tw = Prim(PrimitiveType.Cube, "LifeguardTower", world, new Vector3(40, 3.35f, 40), new Vector3(4.8f, 6.7f, 4.8f), new Color(.95f, .95f, .9f)); tw.AddComponent<BuildingObstacle>(); }
            // trees (knock the bird back): pines along the sea wall, palms by the road
            for (float x = -340; x <= 340; x += 15) { var t = new GameObject("Pine"); t.transform.SetParent(world); t.transform.position = new Vector3(x + Random.Range(-4, 4), 0, 156 + Random.Range(-2, 3)); Prim(PrimitiveType.Cylinder, "Trunk", t.transform, new Vector3(0, 3, 0), new Vector3(.8f, 3, .8f), new Color(.35f, .24f, .15f)); Prim(PrimitiveType.Sphere, "Crown", t.transform, new Vector3(0, 9, 0), new Vector3(6.6f, 8, 6.6f), new Color(.16f, .38f, .2f)); var to = t.AddComponent<TreeObstacle>(); to.r = 3.4f; to.h = 13; }
            for (float x = -330; x <= 330; x += 38) { var t = new GameObject("Palm"); t.transform.SetParent(world); t.transform.position = new Vector3(x + Random.Range(-6, 6), 0, 166 + Random.Range(-2, 2)); Prim(PrimitiveType.Cylinder, "Trunk", t.transform, new Vector3(0, 4, 0), new Vector3(.7f, 4, .7f), new Color(.5f, .38f, .24f)); Prim(PrimitiveType.Sphere, "Fronds", t.transform, new Vector3(0, 8.6f, 0), new Vector3(6, 1.6f, 6), new Color(.2f, .5f, .22f)); var to = t.AddComponent<TreeObstacle>(); to.r = 3; to.h = 10; }
            var enoshima = Prim(PrimitiveType.Sphere, "Enoshima", world, new Vector3(-430, 0, -330), new Vector3(220, 120, 160), new Color(.28f, .5f, .3f));
            Prim(PrimitiveType.Sphere, "Fuji", world, new Vector3(250, -80, 900), new Vector3(700, 520, 500), new Color(.45f, .55f, .7f));

            // thermals
            foreach (var xz in new[] { new Vector2(125, 70), new Vector2(35, 118), new Vector2(-62, 52), new Vector2(-132, 104), new Vector2(70, 18) })
            {
                var t = Prim(PrimitiveType.Cylinder, "Thermal", world, new Vector3(xz.x, 55, xz.y), new Vector3(52, 55, 52), new Color(1f, .94f, .72f, .25f));
                var mr = t.GetComponent<Renderer>(); var m = Mat(new Color(1, .94f, .72f, .18f)); SetTransparent(m); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.AddComponent<Thermal>();
            }

            // bird
            var bird = new GameObject("Tonbi"); var bc = bird.AddComponent<BirdController>(); bc.visual = bird.transform;
            Prim(PrimitiveType.Capsule, "Body", bird.transform, Vector3.zero, new Vector3(.9f, 1.1f, .9f), new Color(.42f, .27f, .17f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            Prim(PrimitiveType.Sphere, "Head", bird.transform, new Vector3(0, .15f, 1.1f), Vector3.one * .7f, new Color(.9f, .85f, .75f));
            Prim(PrimitiveType.Cube, "WingL", bird.transform, new Vector3(-2.3f, 0, 0), new Vector3(4f, .08f, 1.3f), new Color(.38f, .24f, .15f));
            Prim(PrimitiveType.Cube, "WingR", bird.transform, new Vector3(2.3f, 0, 0), new Vector3(4f, .08f, 1.3f), new Color(.38f, .24f, .15f));
            Prim(PrimitiveType.Cube, "Tail", bird.transform, new Vector3(0, 0, -1.4f), new Vector3(.9f, .06f, 1.1f), new Color(.5f, .33f, .2f));
            bird.transform.localScale = Vector3.one * 1.35f; bird.transform.position = new Vector3(170, 62, -26);

            // camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.56f, .83f, .93f); cam.farClipPlane = 3000; cam.nearClipPlane = 0.5f;
            var rig = camGo.AddComponent<CameraRig>();

            // manager + hud
            var gmGo = new GameObject("GameManager"); var gm = gmGo.AddComponent<GameManager>(); gmGo.AddComponent<GameHud>();
            gm.bird = bc; gm.cam = rig; gm.sun = sun;

            // humans (6 clusters x 3)
            var hroot = new GameObject("Humans").transform;
            Vector2[] cl = { new Vector2(110, 60), new Vector2(30, 112), new Vector2(-10, 40), new Vector2(-100, 84), new Vector2(-128, 30), new Vector2(60, 24) };
            foreach (var c in cl) for (int k = 0; k < 3; k++)
            {
                var h = new GameObject("Human"); h.transform.SetParent(hroot);
                var ai = h.AddComponent<HumanAI>(); ai.height = Random.value < .15f ? .68f : Random.Range(.92f, 1.08f); h.transform.localScale = Vector3.one * ai.height;
                Color shirt = Color.HSVToRGB(Random.value, .65f, 1f);
                Prim(PrimitiveType.Capsule, "Body", h.transform, new Vector3(0, 1.3f, 0), new Vector3(.9f, .85f, .7f), shirt);
                Prim(PrimitiveType.Sphere, "Head", h.transform, new Vector3(0, 2.4f, 0), Vector3.one * .62f, new Color(.95f, .8f, .65f));
                Prim(PrimitiveType.Cube, "Legs", h.transform, new Vector3(0, .45f, 0), new Vector3(.6f, .9f, .35f), new Color(.2f, .3f, .5f));
                var umb = Prim(PrimitiveType.Sphere, "Umbrella", h.transform, new Vector3(0, 3.1f, 0), new Vector3(3.2f, .5f, 3.2f), Color.HSVToRGB(Random.value, .6f, .95f)); umb.SetActive(false); ai.umbrella = umb;
                var food = Prim(PrimitiveType.Sphere, "Food", h.transform, new Vector3(.75f, 1.1f, .35f), Vector3.one * .55f, Color.white); ai.foodAnchor = food.transform;
                var tm = new GameObject("Badge").AddComponent<TextMesh>(); tm.transform.SetParent(h.transform, false); tm.transform.localPosition = new Vector3(0, 3.7f, 0);
                tm.fontSize = 64; tm.characterSize = .12f; tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold; tm.gameObject.SetActive(false); ai.badge = tm;
                ai.Init(new Vector3(Mathf.Clamp(c.x + Random.Range(-18, 18), -165, 165), 0, Mathf.Clamp(c.y + Random.Range(-14, 14), 12, 146)));
                gm.humans.Add(ai);
            }
            foreach (var h in gm.humans) { var f = h.foodAnchor.GetComponent<MeshRenderer>(); h.foodIndex = Random.Range(0, GameManager.Foods.Length); f.sharedMaterial.color = GameManager.Foods[h.foodIndex].color; }

            // animals: 3 cats (small, fast) + 2 guard dogs
            var aroot = new GameObject("Animals").transform;
            for (int i = 0; i < 5; i++)
            {
                bool dog = i >= 3; var a = new GameObject(dog ? "Dog" : "Cat"); a.transform.SetParent(aroot); a.transform.position = new Vector3(Random.Range(-150, 150), 0, Random.Range(20, 130));
                var ai = a.AddComponent<AnimalAI>(); ai.kind = dog ? AKind.Dog : AKind.Cat; Color fur = dog ? new Color(.62f, .42f, .22f) : Random.value < .5f ? new Color(.85f, .55f, .25f) : new Color(.25f, .25f, .27f);
                float sc = dog ? 1.4f : 0.9f;
                Prim(PrimitiveType.Capsule, "Body", a.transform, new Vector3(0, .55f * sc, 0), new Vector3(.4f * sc, .55f * sc, .4f * sc), fur).transform.localRotation = Quaternion.Euler(90, 0, 0);
                Prim(PrimitiveType.Sphere, "Head", a.transform, new Vector3(0, .75f * sc, .62f * sc), Vector3.one * .34f * sc, fur);
                var tl = new GameObject("Tail").transform; tl.SetParent(a.transform, false); tl.localPosition = new Vector3(0, .65f * sc, -.6f * sc); Prim(PrimitiveType.Capsule, "TailMesh", tl, new Vector3(0, .0f, -.3f * sc), new Vector3(.08f * sc, .3f * sc, .08f * sc), fur).transform.localRotation = Quaternion.Euler(90, 0, 0); ai.tail = tl;
                var legs = new Transform[4];
                for (int l = 0; l < 4; l++) { var lg = new GameObject("Leg" + l).transform; lg.SetParent(a.transform, false); lg.localPosition = new Vector3((l % 2 == 0 ? -1 : 1) * .15f * sc, .4f * sc, (l < 2 ? .35f : -.35f) * sc); Prim(PrimitiveType.Cylinder, "L", lg, new Vector3(0, -.2f * sc, 0), new Vector3(.1f * sc, .2f * sc, .1f * sc), fur); legs[l] = lg; }
                ai.legs = legs;
            }
            // vigilantes (hidden until heat rises)
            var vm = new GameObject("Vigilantes").AddComponent<VigilanteManager>();
            for (int i = 0; i < 3; i++)
            {
                var v = new GameObject("Vigilante" + i); v.transform.SetParent(vm.transform);
                Prim(PrimitiveType.Capsule, "Body", v.transform, new Vector3(0, 1.3f, 0), new Vector3(.9f, .85f, .7f), new Color(1f, .85f, .1f));
                Prim(PrimitiveType.Sphere, "Head", v.transform, new Vector3(0, 2.4f, 0), Vector3.one * .62f, new Color(.95f, .8f, .65f));
                Prim(PrimitiveType.Cube, "Cap", v.transform, new Vector3(0, 2.75f, .05f), new Vector3(.7f, .2f, .75f), new Color(.1f, .15f, .3f));
                Prim(PrimitiveType.Cube, "Legs", v.transform, new Vector3(0, .45f, 0), new Vector3(.6f, .9f, .35f), new Color(.1f, .15f, .3f));
                v.SetActive(false); vm.vigs.Add(v.transform);
            }
            // weather + clouds
            var wx = new GameObject("Weather").AddComponent<WeatherSystem>(); wx.sun = sun;
            new GameObject("Clouds").AddComponent<CloudField>();

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            var path = "Assets/Scenes/TonbiPlayable.unity"; System.IO.Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new System.IO.IOException("Could not save " + path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            ValidateSavedScene();
            Debug.Log("[Tonbi] Scene built: " + path + "  -> press Play (tap スタート).");
        }

        [MenuItem("Tonbi/Validate Saved Scene")]
        public static void ValidateSavedScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Stop Play before checking the saved scene.");
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/TonbiPlayable.unity");
            int missing = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    foreach (var r in t.GetComponents<Renderer>())
                        foreach (var material in r.sharedMaterials)
                            if (!material) missing++;
                }
            var gm = Object.FindFirstObjectByType<GameManager>();
            int buildings = Object.FindObjectsByType<BuildingObstacle>(FindObjectsSortMode.None).Length;
            int trees = Object.FindObjectsByType<TreeObstacle>(FindObjectsSortMode.None).Length;
            int thermals = Object.FindObjectsByType<Thermal>(FindObjectsSortMode.None).Length;
            if (missing > 0 || !gm || !gm.bird || !gm.cam || gm.humans.Count != 18 || buildings != 50 || trees != 64 || thermals != 5)
                throw new System.InvalidOperationException("Saved scene validation failed: missing=" + missing + ", buildings=" + buildings + ", trees=" + trees + ", thermals=" + thermals);
            Debug.Log("[Tonbi] Saved scene reopened: missing=0, humans=18, buildings=50, trees=64, thermals=5, materials=OK");
        }

        [InitializeOnLoadMethod]
        static void ResumeBuildAfterReload()
        {
            if (SessionState.GetBool("Tonbi.BuildRequested", false))
                EditorApplication.update += BuildAfterPlay;
        }

        static void BuildAfterPlay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= BuildAfterPlay;
            Build();
        }

        static void SetTransparent(Material m)
        {
            if (m.HasProperty("_Mode"))
            {
                m.SetFloat("_Mode", 3);
                m.DisableKeyword("_ALPHATEST_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
            }
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        }
    }
}
#endif
