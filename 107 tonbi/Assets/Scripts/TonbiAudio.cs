using UnityEngine;
namespace Tonbi
{
    /// <summary>Imported PCM effects work through AudioSource on both Editor and Web; no audio-thread synthesis.</summary>
    public class TonbiAudio : MonoBehaviour
    {
        public static TonbiAudio Instance;
        public bool Muted {get; private set;}
        public bool Ready {get; private set;}
        public bool Unlocked {get; private set;}
        readonly string[] names={"kite-call","wing","snatch","impact","bark","cat","alert","launch","finish","net"};
        AudioClip[] clips; AudioSource[] voices; AudioSource sea,wind; GameManager gm; int next;float callAt;
        void Awake()
        {
            Instance=this;gm=GetComponent<GameManager>();Muted=PlayerPrefs.GetInt("tonbi_audio_muted",0)!=0;
            clips=new AudioClip[names.Length];Ready=true;
            for(int i=0;i<clips.Length;i++){clips[i]=Resources.Load<AudioClip>("Audio/"+names[i]);Ready&=clips[i]!=null;}
            voices=new AudioSource[8];for(int i=0;i<voices.Length;i++) voices[i]=Source("Effect "+i);
            sea=Source("Sea ambience");sea.clip=Resources.Load<AudioClip>("Audio/sea");sea.loop=true;
            wind=Source("Flight wind");wind.clip=Resources.Load<AudioClip>("Audio/wind");wind.loop=true;
            Ready&=sea.clip && wind.clip;ApplyMute();
        }
        AudioSource Source(string name){var go=new GameObject(name);go.transform.SetParent(transform,false);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.volume=.65f;s.dopplerLevel=0;s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=12;s.maxDistance=140;return s;}
        public void Unlock(){if(Unlocked)return;Unlocked=true;sea.volume=.11f;sea.Play();wind.volume=0;wind.Play();callAt=Time.unscaledTime+11;}
        public void ToggleMute(){Muted=!Muted;PlayerPrefs.SetInt("tonbi_audio_muted",Muted?1:0);ApplyMute();}
        void ApplyMute(){if(sea)sea.mute=Muted;if(wind)wind.mute=Muted;if(voices!=null)foreach(var s in voices)s.mute=Muted;}
        public static void Play(int id,float volume=.65f,Vector3? position=null)
        {
            var a=Instance;if(!a || !a.Unlocked || id<0 || id>=a.clips.Length || !a.clips[id])return;
            var s=a.voices[a.next++%a.voices.Length];s.Stop();s.clip=a.clips[id];s.pitch=id==0?Random.Range(.97f,1.03f):Random.Range(.95f,1.05f);s.volume=volume;s.spatialBlend=position.HasValue ? .7f : 0;
            s.transform.position=position??(Camera.main?Camera.main.transform.position:Vector3.zero);s.Play();
        }
        public static void Call(){if(!Instance)return;Instance.Unlock();Play(0,.7f);Instance.callAt=Time.unscaledTime+Random.Range(10,17);}
        void Update()
        {
            if(!gm)return;
            if(TonbiInput.MutePressed)ToggleMute();if(TonbiInput.CallPressed)Call();
            if(!Unlocked)return;
            float speed=Mathf.InverseLerp(16,76,gm.bird.v);
            wind.volume=Mathf.Lerp(wind.volume,gm.playing ? .035f+speed*speed*.23f+(gm.bird.diving ? .13f : 0):0,Time.unscaledDeltaTime*4);
            wind.pitch=.8f+speed*.5f;
            if(gm.playing && Time.unscaledTime>callAt)Call();
        }
        void OnApplicationPause(bool paused){if(!Unlocked)return;if(paused){sea.Pause();wind.Pause();foreach(var s in voices)s.Pause();}else{sea.UnPause();wind.UnPause();}}
        void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
