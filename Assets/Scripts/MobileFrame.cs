// [INPUT]: 屏幕尺寸、安全区、页面类型和设计坐标。
// [OUTPUT]: 布局矩形、首页按钮行、教学悬浮空间、技能入口、触点换算和底栏。
// [POS]: BloomGame 共用的竖屏适配与尺寸变更入口。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using UnityEngine;

namespace SatinBloom {
// Screen pixels use a bottom-left origin. The existing artwork uses top-left
// coordinates in a centered 390 x 844 frame. Keep a single inverse for input.
public struct MobileFrame {
    public Rect bounds,screen,safe,content,board;
    public float scale,sky,buttons,tray,headerDelta,roadScale,maxScroll;
    public float Top=>content.yMin;
    public float Bottom=>content.yMax;
    public float Left=>content.xMin;
    public float Right=>content.xMax;
    public float RewardScale=>Mathf.Min(1,(content.height-218)/533);
    public float RewardLift=>234*(1-RewardScale);
    public float Compact=>Mathf.Min(1,Mathf.Max(0,(844-content.height)/204));
    public float LessonPitch=>Mathf.Min(82,Mathf.Max(53,67+(content.height-844)*.07f));
    public float LessonTop=>Bottom-160-2.12f*LessonPitch;
    public float LessonHeight=>Mathf.Min((LessonTop-Top)*.90f,content.width*1.42f);
    public float LessonX=>Left+(content.width-167)*.5f;
    // Pearl.html uses a 360 × 754 artboard. Keep controls square and allow
    // vertical whitespace to take up the difference on short and tall screens.
    public float Unit=>Mathf.Max(1,Mathf.Min(content.width/360,content.height/690));
    public float X(float px)=>Left+content.width*(px/360);
    public float Y(float px)=>Top+content.height*(px/754);
    public float BarY=>Bottom-60*Unit;
    public float MapRow(int row)=>Top+(row==0?47:49+58*row)*Unit;
    public Rect MapButton(bool right,int row)=>new Rect((right?Right-41*Unit:Left+41*Unit)-26*Unit,MapRow(row)-26*Unit,52*Unit,52*Unit);
    public Rect MapProgress=>new Rect(150,MapRow(0)-24,90,48);
    // Tool 3 is the companion. The rack is a separate row, including the ad slot.
    public float ToolY=>Bottom-52*Unit;
    public float ToolX(int index)=>X(54+84*index);
    public Rect ToolTarget(int index)=>new Rect(ToolX(index)-36*Unit,ToolY-34*Unit,72*Unit,68*Unit);
    public Rect SpellButton=>ToolTarget(3);
    public Rect SettingsPane=>new Rect(33,159+56*Compact,324,482-82*Compact);
    public Rect PrivacyPane=>new Rect(15,111+95*Compact,360,572-130*Compact);
    public float PrivacyActions=>748-52*Compact;
    public float SettingsBack=>696-33*Compact;
    public float VersionLabel=>753-39*Compact;
    public Rect NameZone=>new Rect(Left+8*Unit,board.yMin-73*Unit,164*Unit,54*Unit);
    public Rect TrayZone=>new Rect(195-169*Unit,tray-41*Unit,338*Unit,82*Unit);
    // The final ornament encloses the ad well. Its center becomes the new
    // playable well at six slots. Modal sheets leave the row at the same pitch.
    public static int RackCount(int capacity,bool fourSlot)=>fourSlot?Mathf.Min(6,capacity+1):capacity;
    public float RackPitch(int sockets)=>(sockets<=5?52:47.5f)*Unit;
    public Rect RackCell(int capacity,int index,bool fourSlot=true){
        int sockets=RackCount(capacity,fourSlot);
        float pitch=RackPitch(sockets);
        float cx=195+(index-(sockets-1)*.5f)*pitch;
        float w=pitch*.90f,h=pitch*.985f;
        return new Rect(cx-w*.5f,tray-h*.5f,w,h);
    }
    public Rect ExpansionHit(int capacity){
        var cell=RackCell(capacity,capacity);
        return new Rect(cell.x-1.4f*Unit,cell.y-10*Unit,cell.width+12*Unit,cell.height+13*Unit);
    }
    public Rect ExpansionBadge(int capacity){
        var slot=RackCell(capacity,capacity);
        return new Rect(slot.xMax-15*Unit,slot.y-8*Unit,22*Unit,22*Unit);
    }
    public Rect DeckCard{
        get{
            float w=Mathf.Min(content.width*.68f,(content.height-246)*.62f);
            float h=w/.62f;
            return new Rect(195-w*.5f,422-29-h*.5f,w,h);
        }
    }
    public float DeckPitch=>content.width*.41f;
    public struct DeckPose {
        public float x,y,angle,size,opacity;
        public bool Contains(Rect card,Vector2 pt){
            if(size<=0||opacity<.01f)return false;
            double rad=angle*System.Math.PI/180;
            float sin=(float)System.Math.Sin(rad),cos=(float)System.Math.Cos(rad);
            float dx=pt.x-x,dy=pt.y-y;
            float localY=(dx*sin+dy*cos)/size;
            float radius=localY<0?Mathf.Min(card.width,card.height)*.5f:22;
            float h=Mathf.Max(0,System.Math.Abs(dx*cos-dy*sin)/size-card.width*.5f+radius);
            float v=Mathf.Max(0,System.Math.Abs(localY)-card.height*.5f+radius);
            return h*h+v*v<=radius*radius;
        }
    }
    public DeckPose CardPose(float position,float entry){
        float d=System.Math.Abs(position),side=Mathf.Min(1,d);
        float fade=Mathf.Min(1,Mathf.Max(0,(d-1)*2));
        float opacity=1-fade*fade*(3-2*fade);
        // Separate the two leading edges just before the cards change depth.
        float slide=position;
        if(d<1)slide+=.25f*(float)System.Math.Sin(System.Math.PI*position);
        return new DeckPose{
            x=195+slide*DeckPitch*(1-.18f*entry),y=DeckCard.center.y+16*side+10*entry,
            angle=-8*position,size=opacity<.001f?0:(1-.145f*side)*(1-.055f*entry),opacity=opacity
        };
    }
    public static int CardIndex(int index,int step,int count){
        if(count<=1)return 0;
        return ((index+step)%count+count)%count;
    }
    public Vector2 Local(Vector2 px)=>new Vector2((px.x-bounds.xMin)/scale,(bounds.yMax-px.y)/scale);
    public Vector2 Pixel(Vector2 local)=>new Vector2(bounds.xMin+local.x*scale,bounds.yMax-local.y*scale);
    public static MobileFrame Fit(int w,int h,Rect area,bool flexible){
        w=Mathf.Max(1,w);h=Mathf.Max(1,h);
        area=Rect.MinMaxRect(Mathf.Max(0,area.xMin),Mathf.Max(0,area.yMin),
                             Mathf.Min(w,area.xMax),Mathf.Min(h,area.yMax));
        if(area.width<1||area.height<1)area=new Rect(0,0,w,h);
        float scale=Mathf.Min(area.width/390f,area.height/(flexible?640:844));
        var v=new MobileFrame{scale=scale};
        v.bounds=new Rect(area.center.x-195*scale,area.center.y-422*scale,390*scale,844*scale);
        var tl=v.Local(new Vector2(0,h));
        v.screen=new Rect(tl.x,tl.y,w/scale,h/scale);
        float sw=area.width/scale,sh=area.height/scale;
        v.safe=new Rect(195-sw/2,422-sh/2,sw,sh);
        float cw=flexible?Mathf.Min(sw,510):390;
        float ch=flexible?Mathf.Min(sh,1000):844;
        v.content=new Rect(195-cw/2,422-ch/2,cw,ch);
        // Keep the rack and the tool row at their authored size. The board
        // and the space above it share the remaining height.
        v.buttons=v.Bottom-54;
        v.tray=v.Bottom-150.5f*v.Unit;
        float boardHeight=Mathf.Min(cw*1.09f,348*v.Unit+(ch-754*v.Unit)*.56f);
        float boardBottom=v.tray-45.5f*v.Unit;
        v.board=new Rect(195-cw/2+7.6f,boardBottom-boardHeight,cw-13,boardHeight);
        v.headerDelta=v.board.yMin-263.7f;
        v.sky=v.board.yMin-v.Top-2;
        v.roadScale=cw/390f;
        v.maxScroll=Mathf.Max(0,2065*v.roadScale-ch);
        return v;
    }
}
#if !BLOOM_LAYOUT_CHECK
public partial class BloomGame {
    MobileFrame layout;
    int layoutRevision,oldWidth,oldHeight;
    bool oldFlexible;
    Rect? simulatedSafe;
    // Keep the full decorative frame on the unzoomed portrait page.
    bool Flexible=>route!="Viewer"||zoom>1||bare;
    void SimulateInsets(string[] args){
        int i=System.Array.IndexOf(args,"-slotInsets");
        if(i<0||i+1>=args.Length)return;
        var a=System.Array.ConvertAll(args[i+1].Split(','),int.Parse);
        simulatedSafe=Rect.MinMaxRect(a[0],a[1],Screen.width-a[2],Screen.height-a[3]);
    }
    Rect ReadSafeArea(){
        if(qa!=null&&simulatedSafe.HasValue)return simulatedSafe.Value;
        Rect area=Screen.safeArea;
#if UNITY_ANDROID && !UNITY_EDITOR
        // Leave space for the transient home gesture in immersive mode even
        // when the system reports a full-height safe area.
        if(area.height>0)area.yMin=Mathf.Max(area.yMin,Mathf.Min(area.width,area.height)*.03f);
#endif
        return area;
    }
    bool LayoutChanged=>oldWidth!=Screen.width||oldHeight!=Screen.height||oldFlexible!=Flexible||prevSafe!=ReadSafeArea();
    void Resize(){
        oldWidth=Screen.width;oldHeight=Screen.height;oldFlexible=Flexible;prevSafe=ReadSafeArea();
        layout=MobileFrame.Fit(oldWidth,oldHeight,prevSafe,oldFlexible);
        scale=layout.scale;
        root.anchoredPosition=layout.bounds.position;root.localScale=Vector3.one*scale;
        layoutRevision++;
        CancelTouch();pinched=Input.touchCount>0;queued=-1;
        if(play?.puzzle!=null)Positions();
        if(route=="Viewer")LimitPan();
        dirty=true;
    }
    // Full-bleed scenery can extend behind system bars. Text, controls, tiles
    // and hit tests stay inside the safe rectangle.
    void Scenery(string key){
        var tex=Art(key);Rect viewport=layout.screen;
        float ratio=tex.width/(float)tex.height;
        float h=Mathf.Max(viewport.height,viewport.width/ratio);
        Pic(key,Box(viewport.center.x,viewport.center.y,h*ratio,h));
    }
    void Footer(string key,float top,float height){
        Rect full=layout.screen;
        float l=Mathf.Max(0,-full.xMin),r=Mathf.Max(0,full.xMax-W),extra=full.yMax-top-height;
        // Slice the empty portions of the enamel. The corners and the
        // entire center containing the original artwork stay at 1:1.
        void Slice(float x,float width,float sourceX,float sourceWidth){
            var uv=new Rect(sourceX/W,0,sourceWidth/W,1);
            Pic("Board/"+key,new Rect(x,top,width,height),uv:uv);
            if(extra>.01f){
                uv.height=.5f/height;
                Pic("Board/"+key,new Rect(x,top+height,width,extra),uv:uv);
            }
        }
        if(l+r<.01f){Slice(0,W,0,W);return;}
        const float cap=32,strip=4;
        if(l>.01f){
            Slice(-l,cap,0,cap);
            Slice(cap-l,strip+l,cap,strip);
        }
        float a=l>.01f?cap+strip:0,b=r>.01f?cap+strip:0;
        Slice(a,W-a-b,a,W-a-b);
        if(r>.01f){
            Slice(W-cap-strip,strip+r,W-cap-strip,strip);
            Slice(W-cap+r,cap,W-cap,cap);
        }
    }
}
#endif
}
