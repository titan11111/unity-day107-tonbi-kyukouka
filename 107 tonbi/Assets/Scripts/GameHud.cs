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
            var sound=TonbiAudio.Instance;
            Rect mute=new Rect(safe.xMax-116*q,safe.y+8*q,104*q,44*q);   // >= 44 px touch targets
            if(Button(mute,sound&&sound.Muted?"音 OFF":"音 ON",ink,small)&&sound)sound.ToggleMute();
            Rect call=new Rect(safe.xMax-228*q,safe.y+8*q,104*q,44*q);
            if(Button(call,Touch?"鳴く":"鳴く  C",ink,small))TonbiAudio.Call();
            if(!gm.playing){Overlay();return;}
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
            Target();FishMarker();PreyMarker();Controls();
            if(gm.bird.diving) SpeedLines();
            if(gm.cutT>0)
            {
                float width=Mathf.Min(safe.width*.86f,560*q),pop=1+Mathf.Sin(Mathf.Clamp01((1.5f-gm.cutT)*5)*Mathf.PI)*.04f;
                Rect cut=new Rect(W/2-width/2,H*.20f,width,83*q*pop);Panel(cut,new Color(.025f,.10f,.14f,.92f));
                Text(new Rect(cut.x,cut.y,cut.width,42*q),gm.cutName+" をゲット！",medium,gold);
                Text(new Rect(cut.x+8*q,cut.y+40*q,cut.width-16*q,38*q),gm.cutSub,small);
            }
            else if(gm.toastT>0)
            {
                Text(new Rect(safe.x,H*.22f,safe.width,46*q),gm.toast,medium,gold);
                Text(new Rect(safe.x,H*.22f+42*q,safe.width,38*q),gm.toastSub,small);
            }
        }
        void Overlay()
        {
            float q=scale;bool portrait=safe.height>safe.width*1.1f;bool result=gm.hasRun;
            float width=Mathf.Min(safe.width*.9f,(portrait?450:420)*q);
            float height=Mathf.Min(safe.height*.76f,(result?410:360)*q);
            float x=portrait||result?safe.center.x-width/2:safe.x+safe.width*.055f;
            float y=result?safe.center.y-height/2:portrait?safe.yMax-height-22*q:safe.center.y-height/2;
            var card=new Rect(x,y,width,height);Panel(card,ink);
            Text(new Rect(x+18*q,y+12*q,width-36*q,26*q),result?"F L I G H T   R E P O R T":"S H O N A N   /   B L A C K   K I T E",tiny,gold);
            if(!result)
            {
                Text(new Rect(x+8*q,y+42*q,width-16*q,94*q),"トンビ急降下",hero);
                Text(new Rect(x+18*q,y+144*q,width-36*q,35*q),"湘南の空を、かっさらえ。",medium,gold);
                Text(new Rect(x+22*q,y+198*q,width-44*q,53*q),"背後から狙い、翼を引いて急降下。\n食べ物をつかんだら、風に乗れ。",small);
            }
            else
            {
                string rank=gm.score>=8000?"S":gm.score>=4500?"A":gm.score>=2000?"B":"C";
                Text(new Rect(x,y+43*q,width,73*q),rank+"  RANK",hero,gold);
                Text(new Rect(x,y+120*q,width,58*q),gm.score.ToString("N0"),hero);
                Text(new Rect(x+16*q,y+193*q,width-32*q,70*q),"ゲット "+gm.count+"（魚 "+gm.fishCount+"）"+(NatureLife.Instance?" ネズミ "+NatureLife.Instance.MouseCount+" ガ "+NatureLife.Instance.MothCount+" 魚影 "+NatureLife.Instance.ShoalCount:"")+"  /  最大コンボ "+gm.maxCombo+"\nステルス "+gm.stealthCount+"  /  BEST "+gm.best.ToString("N0"),small);
            }
            Rect start=new Rect(x+22*q,card.yMax-89*q,width-44*q,49*q);
            if(Button(start,result?"もう一度、空へ":"飛び立つ  ›",coral,medium))gm.StartGame();
            Text(new Rect(x+10*q,card.yMax-37*q,width-20*q,34*q),(Touch?"左ドラッグ＝移動／下に引くと着陸・歩行\n右の「急降下」長押し　「羽ばたき」で離陸":"左ドラッグ / WASD    急降下 SPACE    羽ばたき F\n低空で下 or Sで着陸（屋上・砂浜）→ 歩ける"),tiny,new Color(.76f,.85f,.87f));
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
        void FishMarker()
        {
            var fs=FishSchool.Instance;if(fs==null||!cam||!gm.playing||gm.bird.Standing)return;
            Vector3 fp;string label;float d;if(!fs.Nearest(gm.bird.transform.position,out fp,out label,out d))return;
            var p=cam.WorldToScreenPoint(fp);
            if(p.z<=0||p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)return;
            float q=scale,x=p.x,y=Screen.height-p.y,r=Mathf.Clamp(800/Mathf.Max(d,1),11,24)*q;Color c=new Color(.55f,.92f,1f);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
            {Panel(new Rect(x+sx*r-(sx>0?9*q:0),y+sy*r,9*q,2*q),c,pixel);Panel(new Rect(x+sx*r,y+sy*r-(sy>0?9*q:0),2*q,9*q),c,pixel);}
            Text(new Rect(x-90*q,y+r+3*q,180*q,25*q),label+"  "+Mathf.RoundToInt(d)+"m",tiny,c);
        }
        void PreyMarker()
        {
            var ns=NatureLife.Instance;if(ns==null||!cam||!gm.playing||gm.bird.Standing)return;
            Vector3 wp;string label;float d;if(!ns.Nearest(gm.bird.transform.position,out wp,out label,out d))return;
            var p=cam.WorldToScreenPoint(wp);
            if(p.z<=0||p.x<0||p.x>Screen.width||p.y<0||p.y>Screen.height)return;
            float q=scale,x=p.x,y=Screen.height-p.y,r=Mathf.Clamp(800/Mathf.Max(d,1),11,24)*q;Color c=new Color(1f,.85f,.4f);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2)
            {Panel(new Rect(x+sx*r-(sx>0?9*q:0),y+sy*r,9*q,2*q),c,pixel);Panel(new Rect(x+sx*r,y+sy*r-(sy>0?9*q:0),2*q,9*q),c,pixel);}
            Text(new Rect(x-90*q,y+r+3*q,180*q,25*q),label+"  "+Mathf.RoundToInt(d)+"m",tiny,c);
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
