using System.Collections.Generic;
using UnityEngine;

namespace Tonbi
{
    /// <summary>One responsive IMGUI surface: safe-area HUD, circular touch controls, title and result.</summary>
    public class GameHud : MonoBehaviour
    {
        GameManager gm; Camera cam; Texture2D pixel,round,circle,vignette;
        GUIStyle tiny,small,medium,large,hero; float scale,lastScale=-1; Rect safe;
        readonly Color ink=new Color(.025f,.10f,.14f,.84f),coral=new Color(1,.35f,.23f),gold=new Color(1,.78f,.31f),mint=new Color(.48f,1,.77f);
        void Start()
        {
            gm=GameManager.Instance;cam=Camera.main;
            pixel=Texture2D.whiteTexture;round=Shape(false);circle=Shape(true);
            vignette=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float r=new Vector2((x-31.5f)/31.5f,(y-31.5f)/31.5f).magnitude;vignette.SetPixel(x,y,new Color(.015f,.07f,.1f,Mathf.SmoothStep(.35f,1,r)*.28f));}
            vignette.Apply();
        }
        Texture2D Shape(bool circular)
        {
            var t=new Texture2D(96,96,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<96;y++)for(int x=0;x<96;x++)
            {
                var p=new Vector2(Mathf.Abs(x-47.5f),Mathf.Abs(y-47.5f));
                float d=circular?p.magnitude-46: new Vector2(Mathf.Max(0,p.x-32),Mathf.Max(0,p.y-32)).magnitude-14;
                t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(1-d)));
            }
            t.Apply();return t;
        }
        GUIStyle Style(float size,FontStyle weight=FontStyle.Normal)
        {return new GUIStyle{font=TonbiFont.Get(),fontSize=Mathf.RoundToInt(size*scale),fontStyle=weight,alignment=TextAnchor.MiddleCenter,richText=true,normal={textColor=Color.white},wordWrap=true};}
        void Styles()
        {
            safe=new Rect(Screen.safeArea.x,Screen.height-Screen.safeArea.yMax,Screen.safeArea.width,Screen.safeArea.height);
            scale=Mathf.Clamp(Mathf.Min(safe.width,safe.height)/560f,.7f,2.2f);
            if(Mathf.Abs(lastScale-scale)<.01f)return;lastScale=scale;
            tiny=Style(11);small=Style(16);medium=Style(22,FontStyle.Bold);large=Style(38,FontStyle.Bold);hero=Style(59,FontStyle.Bold);
        }
        void Panel(Rect r,Color c,Texture2D texture=null){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,texture?texture:round);GUI.color=old;}
        void Text(Rect r,string text,GUIStyle style,Color? color=null)
        {var old=GUI.contentColor;GUI.contentColor=color??Color.white;GUI.Label(r,text,style);GUI.contentColor=old;}
        bool Button(Rect r,string text,Color color,GUIStyle style)
        {Panel(new Rect(r.x,r.y+4*scale,r.width,r.height),new Color(0,.02f,.04f,.45f));Panel(r,color);Text(r,text,style);return GUI.Button(r,GUIContent.none,GUIStyle.none);}
        void OnGUI()
        {
            if(!gm || !circle)return;Styles();float q=scale,W=Screen.width,H=Screen.height;
            GUI.depth=-10;GUI.DrawTexture(new Rect(0,0,W,H),vignette);
            if(!gm.playing&&gm.hasRun)Panel(new Rect(0,0,W,H),new Color(.02f,.08f,.13f,.78f),pixel);
            var sound=TonbiAudio.Instance;
            Rect mute=new Rect(safe.xMax-116*q,safe.y+8*q,104*q,44*q);   // >= 44 px touch targets
            if(Button(mute,sound&&sound.Muted?"音 OFF":"音 ON",ink,small)&&sound)sound.ToggleMute();
            Rect call=new Rect(safe.xMax-228*q,safe.y+8*q,104*q,44*q);
            if(Button(call,Touch?"鳴く":"鳴く  C",ink,small))TonbiAudio.Call();
            if(!gm.playing){Overlay();return;}
            HawkEye();
            float top=safe.y+12*q,left=safe.x+14*q;
            float scoreWidth=Mathf.Min(180*q,safe.width*.30f);
            Panel(new Rect(left,top,scoreWidth,71*q),ink);
            Text(new Rect(left,top+4*q,scoreWidth,18*q),"S C O R E",tiny,new Color(.7f,.83f,.86f));
            Text(new Rect(left,top+21*q,scoreWidth,44*q),gm.score.ToString("N0"),large,gold);
            if(gm.combo>1)Text(new Rect(left,top+77*q,scoreWidth,27*q),"COMBO ×"+gm.combo,medium,coral);
            Rect clock=new Rect(safe.center.x-42*q,top,84*q,71*q);Panel(clock,ink);
            Text(new Rect(clock.x,top+3*q,clock.width,18*q),"T I M E",tiny,new Color(.7f,.83f,.86f));
            Text(new Rect(clock.x,top+20*q,clock.width,45*q),Mathf.CeilToInt(gm.time).ToString(),large,gm.time<10?coral:Color.white);
            float heartsY=top+48*q;
            for(int i=0;i<3;i++)Panel(new Rect(safe.xMax-(82-i*24)*q,heartsY,16*q,16*q),i<gm.bird.hp?coral:new Color(1,1,1,.18f),circle);
            string weather=WeatherSystem.Rain>.45f?"雨":WeatherSystem.Wind>4?"強風":WeatherSystem.Dark>.2f?"曇り":"晴れ";
            Text(new Rect(safe.center.x-90*q,top+78*q,180*q,25*q),weather+"  /  風 "+WeatherSystem.Wind.ToString("0.0")+" m/s",tiny);
            float y=safe.yMax-34*q;
            Panel(new Rect(left,y,295*q,25*q),ink);
            Text(new Rect(left,y,295*q,25*q),"高度 "+Mathf.RoundToInt(gm.bird.transform.position.y)+"m   速度 "+Mathf.RoundToInt(gm.bird.v*3.6f)+"km/h",tiny);
            Target();Controls();
            if(gm.bird.diving) SpeedLines();
            if(gm.cutT>0)
            {
                float width=Mathf.Min(safe.width*.86f,560*q),pop=1+Mathf.Sin(Mathf.Clamp01((1.5f-gm.cutT)*5)*Mathf.PI)*.04f;
                Rect cut=new Rect(W/2-width/2,H*.20f,width,83*q*pop);Panel(cut,new Color(.025f,.10f,.14f,.92f));
                Text(new Rect(cut.x,cut.y,cut.width,42*q),gm.cutName+" をゲット！",medium,gold);
                if(gm.cutIcon!=null){float big=92*q*Back(Mathf.Clamp01((1.45f-gm.cutT)/.25f));Bubble(new Vector2(W/2,cut.y-52*q),big,gm.cutIcon,gold);}
                Text(new Rect(cut.x+8*q,cut.y+40*q,cut.width-16*q,38*q),gm.cutSub,small);
            }
            else if(gm.toastT>0)
            {
                Text(new Rect(safe.x,H*.22f,safe.width,46*q),gm.toast,medium,gold);
                Text(new Rect(safe.x,H*.22f+42*q,safe.width,38*q),gm.toastSub,small);
            }
        }
        readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
        Texture2D Icon(string key)
        {Texture2D t;if(!icons.TryGetValue(key,out t)){t=Resources.Load<Texture2D>("Models/D107_Icon_"+key);icons[key]=t;}return t;}
        void DrawIcon(Rect r,string key){var t=key!=null?Icon(key):null;if(t)GUI.DrawTexture(r,t,ScaleMode.ScaleToFit);}
        void Bubble(Vector2 c,float size,string key,Color ring)
        {
            Panel(new Rect(c.x-size/2-3*scale,c.y-size/2-3*scale,size+6*scale,size+6*scale),ring,circle);
            Panel(new Rect(c.x-size/2,c.y-size/2,size,size),new Color(.96f,.98f,1f,.94f),circle);
            DrawIcon(new Rect(c.x-size*.42f,c.y-size*.42f,size*.84f,size*.84f),key);
        }

        // ------------------------------------------------------------ title and ending
        void Overlay()
        {
            if(gm.hasRun)Ending();else Title();
        }
        void Title()
        {
            float q=scale,cx=safe.center.x;bool portrait=safe.height>safe.width*1.1f;
            float width=Mathf.Min(safe.width*.94f,460*q),left=portrait?cx-width/2:safe.x+safe.width*.04f;
            float top=safe.y+(portrait?66:14)*q;
            var head=new Rect(left,top,width,(portrait?146:108)*q);Panel(head,new Color(.02f,.09f,.13f,.62f));
            Text(new Rect(left,head.y+6*q,width,22*q),"湘南の空、トンビになる。",small,new Color(.8f,.92f,.95f));
            Text(new Rect(left,head.y+28*q,width,(portrait?66:46)*q),"トンビ急降下",portrait?hero:large,gold);
            Text(new Rect(left,head.yMax-(portrait?44:32)*q,width,30*q),"鷹の目で、世界を見てみよう",medium);

            float h=(portrait?250:218)*q;var card=new Rect(left,safe.yMax-h-10*q,width,h);Panel(card,ink);
            string[] step={"①  飛ぶ","②  見つける","③  急降下！"},note={"風に乗って","印が獲物","つかみ取る"};
            string[][] pics={new string[0],new[]{"Fish","Mouse"},new[]{"Donut"}};
            float cw=(width-24*q)/3;
            for(int i=0;i<3;i++)
            {
                var c=new Rect(card.x+12*q+cw*i+3*q,card.y+10*q,cw-6*q,(portrait?108:88)*q);Panel(c,new Color(1,1,1,.09f));
                Text(new Rect(c.x,c.y+6*q,c.width,28*q),step[i],small,gold);
                float sz=(portrait?40:28)*q,iy=c.y+36*q;
                if(i==0){Text(new Rect(c.x,iy,c.width,sz),"〜 ◀▶ 〜",small,mint);}
                for(int n=0;n<pics[i].Length;n++)DrawIcon(new Rect(c.center.x-sz*pics[i].Length/2+sz*n,iy,sz,sz),pics[i][n]);
                Text(new Rect(c.x,c.yMax-28*q,c.width,24*q),note[i],tiny,new Color(.8f,.9f,.92f));
            }
            float pulse=1+.03f*Mathf.Sin(Time.unscaledTime*4);
            float bw=(width-44*q)*pulse;var start=new Rect(card.center.x-bw/2,card.yMax-(portrait?116:104)*q,bw,54*q);
            if(Button(start,"空へ飛び立つ  ›",coral,large))gm.StartGame();
            Text(new Rect(card.x+8*q,start.yMax+8*q,width-16*q,card.yMax-start.yMax-12*q),(Touch?"左ドラッグ＝かじ取り　「急降下」長押し＝つかむ\n「羽ばたき」＝上昇":"WASD / ドラッグ＝かじ取り　SPACE長押し＝急降下\nF＝羽ばたき"),tiny,new Color(.76f,.85f,.87f));
        }

        int popped;float endStamp;bool skipped;
        static float Back(float t){t=Mathf.Clamp01(t)-1;return 1+2.7f*t*t*t+1.7f*t*t;}
        void Ending()
        {
            float q=scale,W=Screen.width,H=Screen.height;
            if(endStamp!=gm.endedAt){endStamp=gm.endedAt;popped=0;skipped=false;}
            var haul=gm.haul;int n=haul.Count;
            float gap=n>0?Mathf.Min(.16f,3.2f/n):0,t=Time.unscaledTime-gm.endedAt-.6f;
            if(skipped)t=999;
            float popEnd=gap*n+.35f;
            float width=Mathf.Min(safe.width*.94f,480*q),left=safe.center.x-width/2,top=safe.y+62*q;
            Text(new Rect(left,top,width,30*q),"きょうの狩り",medium,new Color(.8f,.93f,.96f));
            int shown=n==0?0:Mathf.Clamp(Mathf.FloorToInt(t/gap)+1,0,n);if(t<0)shown=0;
            if(Event.current.type==EventType.Repaint && shown>popped){popped=shown;if(!skipped)TonbiAudio.Play(2,.5f);}
            Text(new Rect(left,top+30*q,width,64*q),n==0?"0 ひき":shown+" ゲット！",hero,gold);

            float bottom=safe.yMax-215*q,areaY=top+100*q,areaH=Mathf.Max(60*q,bottom-areaY);
            if(n==0)Text(new Rect(left,areaY,width,areaH),"また飛ぼう！\n空から印を見つけて、\n「急降下」長押しでつかもう",medium);
            else
            {
                int cols=Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(n*width/areaH)),Mathf.Min(3,n),9);
                int rows=Mathf.CeilToInt(n/(float)cols);
                float cell=Mathf.Min(width/cols,areaH/rows,118*q),gx=safe.center.x-cell*cols/2,gy=areaY+(areaH-cell*rows)/2;
                for(int i=0;i<shown;i++)
                {
                    float k=Back((t-gap*i)/.3f);if(k<=0)continue;
                    var c=new Vector2(gx+cell*(i%cols+.5f),gy+cell*(i/cols+.5f));
                    Bubble(c,cell*.84f*k,haul[i],gold);
                }
            }

            float score=Mathf.Clamp01((t-popEnd)/.9f);
            var card=new Rect(left,safe.yMax-205*q,width,195*q);Panel(card,ink);
            Text(new Rect(card.x,card.y+8*q,width,54*q),Mathf.RoundToInt(gm.score*score).ToString("N0")+" 点",large);
            if(t>popEnd+.9f)
            {
                string rank=gm.score>=8000?"S":gm.score>=4500?"A":gm.score>=2000?"B":"C";
                string word=gm.score>=8000?"空の王者！":gm.score>=4500?"腕ききの狩人":gm.score>=2000?"いい目をしてる":"ひなどり、修行中";
                float k=Back((t-popEnd-.9f)/.3f);
                Text(new Rect(card.x,card.y+58*q,width,34*q*k),rank+" ランク  "+word,medium,coral);
                Text(new Rect(card.x+8*q,card.y+92*q,width-16*q,24*q),"最大コンボ "+gm.maxCombo+"　／　BEST "+gm.best.ToString("N0"),tiny,new Color(.76f,.85f,.87f));
            }
            var again=new Rect(card.x+22*q,card.yMax-70*q,width-44*q,56*q);
            if(t>popEnd){if(Button(again,"もう一度、空へ  ›",coral,large))gm.StartGame();}
            else if(Time.unscaledTime-gm.endedAt>.6f)
            {
                Text(again,"タップで早送り",small,new Color(.76f,.85f,.87f));
                if(GUI.Button(new Rect(0,safe.y+60*q,W,H),GUIContent.none,GUIStyle.none))skipped=true;
            }
        }

        // ------------------------------------------------------------ hawk's eye markers
        readonly List<KeyValuePair<Vector3,string>> spots=new List<KeyValuePair<Vector3,string>>();
        void HawkEye()
        {
            if(!cam||gm.bird.Standing)return;
            spots.Clear();
            foreach(var h in gm.humans)if(h&&h.HasFood)spots.Add(new KeyValuePair<Vector3,string>(h.FoodPos,Snacks.Keys[h.foodIndex]));
            if(FishSchool.Instance)FishSchool.Instance.Targets(spots);
            if(NatureLife.Instance)NatureLife.Instance.Targets(spots);
            Vector3 from=gm.bird.transform.position;
            spots.Sort((a,b)=>(a.Key-from).sqrMagnitude.CompareTo((b.Key-from).sqrMagnitude));
            float q=scale;var used=new List<Vector2>();
            foreach(var sp in spots)
            {
                float d=Vector3.Distance(from,sp.Key);if(d>190||used.Count>=7)break;
                var p=cam.WorldToScreenPoint(sp.Key);
                if(p.z<=0||p.x<24*q||p.x>Screen.width-24*q||p.y<Screen.height*.12f||p.y>Screen.height-safe.y-110*q)continue;
                var c=new Vector2(p.x,Screen.height-p.y);
                float size=Mathf.Lerp(46,24,Mathf.InverseLerp(20,170,d))*q;
                bool near=d<45;var bubble=c+Vector2.down*(size*.8f+8*q);
                if(used.Exists(u=>(u-bubble).sqrMagnitude<size*size))continue;used.Add(bubble);
                if(near)size*=1.12f+.08f*Mathf.Sin(Time.time*9);
                Panel(new Rect(c.x-3*q,c.y-3*q,6*q,6*q),gold,circle);
                Bubble(bubble,size,sp.Value,near?coral:new Color(.1f,.25f,.32f,.9f));
                if(near)Text(new Rect(c.x-90*q,c.y+6*q,180*q,24*q),"急降下！",small,gold);
                else if(used.Count<=3)Text(new Rect(c.x-90*q,c.y+4*q,180*q,20*q),Mathf.RoundToInt(d)+"m",tiny);
            }
        }
        static bool Touch{get{return Input.touchSupported;}}
        void Controls()
        {
            float q=scale;var dive=TonbiInput.DiveRect;var flap=TonbiInput.FlapRect;
            Panel(new Rect(dive.x,dive.y+4*q,dive.width,dive.height),new Color(.3f,.06f,.02f,.7f),circle);
            Panel(dive,TonbiInput.Dive?new Color(1,.58f,.32f):coral,circle);
            Text(new Rect(dive.x,dive.y+dive.height*.25f,dive.width,dive.height*.4f),"急降下",medium);
            Text(new Rect(dive.x,dive.y+dive.height*.62f,dive.width,dive.height*.2f),"HOLD",tiny);
            Panel(flap,gm.bird.flapCD>0?new Color(.7f,.67f,.5f,.65f):gold,circle);
            Text(flap,"羽ばたき",small,ink);
            Panel(new Rect(flap.x+flap.width*.2f,flap.y+flap.height*.74f,flap.width*.6f*(1-gm.bird.flapCD/gm.bird.flapCooldown),3*q),ink,pixel);
            Vector2 origin=TonbiInput.StickActive?new Vector2(TonbiInput.StickOrigin.x,Screen.height-TonbiInput.StickOrigin.y):new Vector2(safe.x+74*q,safe.yMax-112*q);
            float r=52*q;
            Panel(new Rect(origin.x-r,origin.y-r,r*2,r*2),new Color(.8f,.95f,1,.13f),circle);
            Vector2 knob=origin+new Vector2(TonbiInput.Stick.x,-TonbiInput.Stick.y)*r*.65f;
            Panel(new Rect(knob.x-20*q,knob.y-20*q,40*q,40*q),new Color(.86f,.96f,1,TonbiInput.StickActive ? .8f : .35f),circle);
        }
        void Target()
        {
            var h=gm.lockTarget;if(!h||!h.HasFood||!cam)return;var p=cam.WorldToScreenPoint(h.FoodPos);
            if(p.z<=0||p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)return;
            float q=scale,x=p.x,y=Screen.height-p.y,r=Mathf.Clamp(1200/Mathf.Max(gm.lockDist,1),17,36)*q;
            Color c=h.state==HState.Guard?coral:h.awareness>.5f?gold:mint;
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
            {Panel(new Rect(x+sx*r-(sx>0?11*q:0),y+sy*r,11*q,2*q),c,pixel);Panel(new Rect(x+sx*r,y+sy*r-(sy>0?11*q:0),2*q,11*q),c,pixel);}
            Text(new Rect(x-90*q,y+r+4*q,180*q,25*q),GameManager.Foods[h.foodIndex].name+"  "+Mathf.RoundToInt(gm.lockDist)+"m",tiny,c);
            Panel(new Rect(x-44*q,y+r+29*q,88*q,4*q),new Color(0,0,0,.4f),pixel);
            Panel(new Rect(x-44*q,y+r+29*q,88*q*h.awareness,4*q),c,pixel);
        }
        void SpeedLines()
        {
            if(Event.current.type!=EventType.Repaint)return;float speed=Mathf.InverseLerp(30,76,gm.bird.v);var old=GUI.matrix;
            Vector2 center=new Vector2(Screen.width*.5f,Screen.height*.45f);float side=Mathf.Min(Screen.width,Screen.height);
            for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI*2/18+.07f*Mathf.Sin(Time.time*4+i);Vector2 dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 from=center+dir*side*(.44f+.05f*Mathf.Repeat(Time.time+i*.31f,1));
                GUIUtility.RotateAroundPivot(a*Mathf.Rad2Deg,from);Panel(new Rect(from.x,from.y,side*(.10f+speed*.14f),1.4f*scale),new Color(.9f,.97f,1,.1f+speed*.18f),pixel);GUI.matrix=old;
            }
        }
        void OnDestroy(){if(round)Destroy(round);if(circle)Destroy(circle);if(vignette)Destroy(vignette);}
    }
}
