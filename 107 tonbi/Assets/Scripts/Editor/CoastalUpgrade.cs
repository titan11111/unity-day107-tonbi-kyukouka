#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Tonbi.EditorTools
{
    public static class CoastalUpgrade
    {
        const string ScenePath="Assets/Scenes/TonbiPlayable.unity";
        [MenuItem("Tonbi/Upgrade Coast and Audio")]
        public static void Upgrade()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SessionState.SetBool("Tonbi.UpgradeRequested",true); EditorApplication.isPlaying=false; return;
            }
            SessionState.SetBool("Tonbi.UpgradeRequested",false);
            EditorSceneManager.OpenScene(ScenePath); Apply(); SaveGeneratedAssets();
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath); AssetDatabase.SaveAssets();
            TonbiSceneBuilder.ValidateSavedScene();
            Debug.Log("[Tonbi] COAST UPGRADE saved: feathered kite, articulated people, sea and foam, town, yachts, surf, audio.");
        }
        [InitializeOnLoadMethod] static void Resume()
        {
            if(SessionState.GetBool("Tonbi.UpgradeRequested",false)) EditorApplication.delayCall+=Wait;
        }
        static void Wait(){if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling){EditorApplication.delayCall+=Wait;return;} Upgrade();}
        public static void Apply()
        {
            var gm=Object.FindFirstObjectByType<GameManager>();
            if(!gm) throw new System.InvalidOperationException("Open the v2 playable scene first.");
            foreach(var name in new[]{"World","Coastal World","SkyDome"}){var old=GameObject.Find(name);if(old) Object.DestroyImmediate(old);}
            var world=new GameObject("Coastal World").transform; CoastalEnvironment.Build(world); SkyDome.Create();
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.42f,.55f,.68f); RenderSettings.ambientEquatorColor=new Color(.35f,.39f,.4f); RenderSettings.ambientGroundColor=new Color(.22f,.2f,.16f);
            RenderSettings.fogStartDistance=300; RenderSettings.fogEndDistance=1800;
            if(gm.sun){gm.sun.intensity=.95f;gm.sun.shadowStrength=.65f;gm.sun.shadows=LightShadows.Soft;}
            var bird=gm.bird;
            for(int i=bird.transform.childCount-1;i>=0;i--) Object.DestroyImmediate(bird.transform.GetChild(i).gameObject);
            var hm=bird.GetComponent<HawkModel>();if(!hm) hm=bird.gameObject.AddComponent<HawkModel>();hm.Build(HawkPalette.Kite());
            var presentation=gm.GetComponent<CoastalPresentation>();if(!presentation) presentation=gm.gameObject.AddComponent<CoastalPresentation>();presentation.model=hm;
            bird.transform.position=CoastalPresentation.TitlePerch;
            bird.transform.rotation=Quaternion.Euler(-HawkModel.PerchPitch*Mathf.Rad2Deg,-20,0);hm.Pose(.1f,1,false,0,0,false);
            var original=gm.humans.ToArray();gm.humans.Clear();var people=new GameObject("Coastal People").transform;
            int seed=300;
            foreach(var old in original)
            {
                Vector3 pos=old.transform.position;float height=old.height;
                var human=HumanFactory.Create(people,seed%2==0,seed++);human.height=height;human.Init(pos);
                human.foodIndex=seed%GameManager.Foods.Length; human.foodAnchor.GetComponent<Renderer>().sharedMaterial.color=GameManager.Foods[human.foodIndex].color;
                gm.humans.Add(human);Object.DestroyImmediate(old.gameObject);
            }
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if ((root.name == "Humans" || root.name == "Coastal People") && root.transform.childCount == 0) Object.DestroyImmediate(root);
            var textureImporter = AssetImporter.GetAtPath("Assets/Resources/Textures/KiteFeathers.png") as TextureImporter;
            if (textureImporter) { textureImporter.maxTextureSize=1024; textureImporter.wrapMode=TextureWrapMode.Repeat; textureImporter.SaveAndReimport(); }
            var vm=Object.FindFirstObjectByType<VigilanteManager>();
            if(vm){for(int i=0;i<vm.vigs.Count;i++){var old=vm.vigs[i];var h=HumanFactory.Create(vm.transform,false,900+i,true);var hgo=h.gameObject;var ht=h.transform;Object.DestroyImmediate(h);hgo.name="Coastal Vigilante"+i;hgo.SetActive(false);vm.vigs[i]=ht;Object.DestroyImmediate(old.gameObject);}}
            var audio=gm.GetComponent<TonbiAudio>();if(!audio) gm.gameObject.AddComponent<TonbiAudio>();
            var camera=gm.cam.GetComponent<Camera>();camera.farClipPlane=5200;camera.nearClipPlane=.3f;
            var eye=CoastalPresentation.TitlePerch+new Vector3(7,2.8f,11);
            gm.cam.transform.position=eye;gm.cam.transform.LookAt(CoastalPresentation.TitlePerch);
        }
        static void SaveGeneratedAssets()
        {
            const string folder="Assets/Generated/Coastal";System.IO.Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var seen=new HashSet<Object>();
            foreach(var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)) Save(mf.sharedMesh,folder,seen);
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)) foreach(var material in renderer.sharedMaterials) Save(material,folder,seen);
            }
        }
        static void Save(Object asset,string folder,HashSet<Object> seen)
        {
            if(!asset || EditorUtility.IsPersistent(asset) || !seen.Add(asset)) return;
            string name=asset.name.Replace('/','_').Replace(' ','_');if(string.IsNullOrEmpty(name)) name="Generated";
            AssetDatabase.CreateAsset(asset,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+name+(asset is Mesh?".asset":".mat")));
        }
    }
}
#endif
