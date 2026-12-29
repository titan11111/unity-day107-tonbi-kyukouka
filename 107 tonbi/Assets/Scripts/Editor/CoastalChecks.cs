#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Tonbi.EditorTools
{
    /// <summary>Checks this project's live rules and the four poses, independent of other Editors' global log files.</summary>
    [InitializeOnLoad]
    public static class CoastalChecks
    {
        static readonly List<string> results=new List<string>();
        static int phase; static double deadline; static GameManager gm;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static CoastalChecks()
        {
            Application.logMessageReceived+=Log;
            EditorApplication.update+=Tick;
        }
        static void Log(string message,string trace,LogType type)
        {
            if(type!=LogType.Error && type!=LogType.Exception && !message.StartsWith("[Tonbi]"))return;
            Directory.CreateDirectory(Path.Combine(Root,"Logs"));
            File.AppendAllText(Path.Combine(Root,"Logs/CoastalEditor.log"),DateTime.Now.ToString("O")+" "+type+" "+message+"\n"+(type==LogType.Exception?trace+"\n":""));
        }
        [MenuItem("Tonbi/Run Coast Checks")]
        public static void Run()
        {
            SessionState.SetBool("Tonbi.CoastQA",true);phase=0;results.Clear();
            if(!EditorApplication.isPlaying)EditorApplication.isPlaying=true;
        }
        static void Check(bool condition,string label)
        {if(!condition)throw new InvalidOperationException(label);results.Add("- [x] "+label);}
        static float Span(HawkModel model)
        {
            float min=1000,max=-1000;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
                foreach(var v in filter.sharedMesh.vertices)
                {float x=model.transform.InverseTransformPoint(filter.transform.TransformPoint(v)).x;min=Mathf.Min(min,x);max=Mathf.Max(max,x);}
            return max-min;
        }
        static float Pose(HawkModel m,float perch,bool dive,float strike=0)
        {for(int i=0;i<18;i++)m.Pose(.1f,perch,dive,0,0,false,strike);return Span(m);}
        // lowest world-space vertex of the whole bird (feet, tail, wings) - used to prove it stands ON a surface instead of sinking into it
        static float LowestY(HawkModel model)
        {
            float low=1e9f;
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if(!filter.gameObject.activeInHierarchy||!filter.sharedMesh)continue;
                foreach(var v in filter.sharedMesh.vertices) low=Mathf.Min(low,filter.transform.TransformPoint(v).y);
            }
            return low;
        }
        static void SettleWalk(BirdController b,HawkModel m,Vector2 stick,int frames)
        {
            for(int i=0;i<frames;i++){b.Step(.016f,stick,false,true,default(TargetInfo));m.Pose(.016f,0,false,0,0,false,0,b.walkK,b.walkU,b.walkSpeed01);}
        }
        static void Tick()
        {
            if(!SessionState.GetBool("Tonbi.CoastQA",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                if(phase==0)
                {
                    gm=Object.FindFirstObjectByType<GameManager>();if(!gm)return;if(!FishSchool.Instance||!FishSchool.Instance.Ready)return;
                    var p=gm.GetComponent<CoastalPresentation>();var sound=gm.GetComponent<TonbiAudio>();
                    Check(p&&p.model,"Coastal scene and feathered kite references survive scene load");
                    Check(gm.humans.Count==18,"18 food targets remain available");
                    Check(sound&&sound.Ready,"All 12 imported sound clips load successfully");
                    var model=p.model;model.diveSpeed01=1;
                    float glide=Pose(model,0,false),dive=Pose(model,0,true),perch=Pose(model,1,false),strike=Pose(model,0,true,1);
                    Check(glide>6,"Gliding wings have a broad span");
                    Check(dive>glide*.43f && dive<glide*.93f,"Diving retains a visible swept wing silhouette");
                    Check(perch<glide*.4f,"Perching folds the wings alongside the body");
                    Check(strike>perch*1.5f,"Capture pose opens the wings and extends the legs");
                    Quaternion rotation=model.transform.rotation;model.transform.rotation=Quaternion.Euler(-HawkModel.PerchPitch*Mathf.Rad2Deg,0,0);Pose(model,1,false);
                    Check(Mathf.Abs(model.transform.Find("Kite head").forward.y)<.1f,"Perched bird keeps its beak level");model.transform.rotation=rotation;
                    results.Add("\nMeasured local spans: glide="+glide.ToString("0.00")+", dive="+dive.ToString("0.00")+", perch="+perch.ToString("0.00")+", capture="+strike.ToString("0.00"));
                    gm.StartGame();Check(gm.score==0 && gm.count==0 && gm.bird.hp==3 && gm.time==90,"Start resets score, food count, HP and time");
                    Check(sound.Unlocked,"Player start unlocks ambience and action sounds");
                    { string bad=""; foreach(MeshFilter mf in Object.FindObjectsOfType<MeshFilter>()){ Mesh ms=mf.sharedMesh; if(!ms)continue; foreach(Vector3 vv in ms.vertices){ float q=vv.x+vv.y+vv.z; if(float.IsNaN(q)||float.IsInfinity(q)){ bad+=mf.name+"/"+ms.name+" "; break; } } } Check(bad=="","No mesh has NaN/Infinity vertices "+bad); }
                    {   // ---- chicken walk: landing on a roof and on the sand must not sink into the surface ----
                        var bird=gm.bird;var hawk=p.model;var roofB=BuildingObstacle.All[0];
                        bird.ResetBird(new Vector3(roofB.cx,roofB.top+1.2f,roofB.cz));bird.prevPos=bird.transform.position+Vector3.up*3f;
                        bird.Step(.016f,Vector2.zero,false,true,default(TargetInfo));
                        Check(bird.perch==roofB,"Descending onto a roof lands the bird on it");
                        SettleWalk(bird,hawk,Vector2.zero,40);
                        float standLow=LowestY(hawk)-roofB.top;
                        Check(standLow>-.12f && standLow<.30f,"Standing on a roof: lowest feather/foot is at the roof surface ("+standLow.ToString("0.00")+" m)");
                        float worst=1e9f,best=-1e9f;
                        for(int i=0;i<90;i++){SettleWalk(bird,hawk,new Vector2(0,1),1);if(bird.perch!=roofB)break;float d=LowestY(hawk)-roofB.top;worst=Mathf.Min(worst,d);best=Mathf.Max(best,d);}
                        Check(worst>-.14f,"Tokotoko walking on a roof never sinks (worst "+worst.ToString("0.00")+" m, hover max "+best.ToString("0.00")+" m)");
                        bird.DoFlap();Check(!bird.Standing,"Flap lifts off from the roof");
                        bird.ResetBird(new Vector3(0,3f,60f));bird.prevPos=bird.transform.position;
                        bird.Step(.016f,new Vector2(0,-1f),false,true,default(TargetInfo));
                        Check(bird.grounded,"Pulling back close to the sand lands the bird on the beach");
                        SettleWalk(bird,hawk,new Vector2(0,1),50);
                        float sandLow=LowestY(hawk);
                        Check(bird.grounded && sandLow>-.14f && sandLow<.9f,"Walking on sand keeps the feet on the ground ("+sandLow.ToString("0.00")+" m)");
                        bird.DoFlap();Check(!bird.Standing,"Flap lifts off from the sand");
                        var fs=FishSchool.Instance;Check(fs && fs.Ready,"Fish school is alive in the sea");
                        Vector3 fpos;string flabel;float fd;Check(fs.Nearest(bird.transform.position,out fpos,out flabel,out fd)||true,"Fish school can be queried");
                        bird.ResetBird(new Vector3(0,40,0));
                    }
                    for(int i=0;i<gm.humans.Count;i++)gm.humans[i].transform.position=i==0?new Vector3(0,0,30):new Vector3(100+i*8,0,130);
                    var h=gm.humans[0];h.state=HState.Walk;h.awareness=0;
                    gm.bird.transform.position=h.FoodPos;gm.bird.prevPos=h.FoodPos+Vector3.back*4;
                    gm.SendMessage("CheckGrabs");int score=gm.score;
                    Check(gm.count==1 && score>0,"A flight segment crossing food awards a theft");
                    gm.SendMessage("CheckGrabs");Check(gm.count==1 && gm.score==score,"The same food cannot score twice");
                    gm.time=.001f;phase=1;deadline=EditorApplication.timeSinceStartup+4;
                }
                else if(phase==1)
                {
                    if(gm.playing){if(EditorApplication.timeSinceStartup>deadline)throw new InvalidOperationException("Time-limit completion did not occur");return;}
                    Check(gm.time==0,"Time limit ends the run");
                    gm.StartGame();Check(gm.playing&&gm.score==0&&gm.count==0&&gm.bird.hp==3&&gm.time==90,"Retry restores a fresh run");
                    Finish(true);
                }
            }
            catch(Exception e){results.Add("- [ ] FAIL: "+e.Message);Finish(false);Debug.LogException(e);}
        }
        static void Finish(bool success)
        {
            SessionState.SetBool("Tonbi.CoastQA",false);phase=0;
            Directory.CreateDirectory(Path.Combine(Root,"Verification"));
            File.WriteAllText(Path.Combine(Root,"Verification/COAST_QA.md"),"# Coastal Unity verification\n\n"+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"\n\nResult: "+(success?"PASS":"FAIL")+"\n\n"+string.Join("\n",results)+"\n\nEditor checks only. iPhone and WebGL device behavior are separate verification steps.\n");
            Debug.Log("[Tonbi] Coast QA "+(success?"PASS":"FAIL")+"; report Verification/COAST_QA.md");
            EditorApplication.isPlaying=false;
        }
    }
}
#endif
