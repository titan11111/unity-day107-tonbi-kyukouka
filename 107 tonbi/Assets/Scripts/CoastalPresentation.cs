using UnityEngine;
namespace Tonbi
{
    public class CoastalPresentation : MonoBehaviour
    {
        public static Vector3 TitlePerch => new Vector3(138,23,128);
        public HawkModel model;
        GameManager gm; float burst, carryT; Transform snack;
        void Awake(){gm=GetComponent<GameManager>(); Application.targetFrameRate=60; QualitySettings.antiAliasing=2; QualitySettings.shadowDistance=125; Shader.SetGlobalFloat("_TonbiGlow",0);}
        void LateUpdate()
        {
            if(!gm || !model) return;
            var b=gm.bird;
            if(gm.playing && TonbiInput.FlapPressed && b.flapCD>.7f) burst=.6f;
            burst=Mathf.Max(0,burst-Time.deltaTime);
            float perch=!gm.hasRun?1:b.perchK;
            float strike=gm.playing && b.diving && gm.lockTarget?Mathf.InverseLerp(23,4,gm.lockDist):0;
            model.diveSpeed01 = Mathf.InverseLerp(28, 76, b.v);
            model.Pose(Time.deltaTime,perch,b.diving,b.roll,burst,b.stun>0,strike,b.walkK,b.walkU,b.walkSpeed01);
            carryT-=Time.deltaTime; model.carrying=carryT>0;
            if(snack) snack.gameObject.SetActive(carryT>0);
            if(SkyDome.Instance) SkyDome.Instance.Apply(Color.Lerp(new Color(.14f,.4f,.72f),new Color(.27f,.35f,.43f),WeatherSystem.Dark),RenderSettings.fogColor,new Color(.43f,.65f,.74f),gm.sun?-gm.sun.transform.forward:Vector3.up,new Color(1,.89f,.65f),0);
        }
        public void Capture(Color color, bool fish = false)
        {
            carryT=3.2f;
            if(!snack && model && model.FootAnchor)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(go.GetComponent<Collider>());
                snack=go.transform; snack.SetParent(model.FootAnchor,false); snack.localScale=Vector3.one*.28f;
            }
            if(snack){snack.GetComponent<Renderer>().material.color=color; snack.localScale=fish?new Vector3(.16f,.62f,.2f):Vector3.one*.28f; snack.localPosition=fish?new Vector3(0,-.28f,0):Vector3.zero;}
        }
    }
}
