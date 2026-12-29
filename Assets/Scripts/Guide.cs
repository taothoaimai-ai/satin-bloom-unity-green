// [INPUT]: Luin 图集、五对教学牌、玩家手势与安全区。
// [OUTPUT]: 原版瓷牌与青金教学界面，保留露茵动作、教学步骤与触摸区域。
// [POS]: BloomGame 的 Guide 页面。沿用主线的飞牌、音效与存档。
// [PROTOCOL]: 变更时更新此头部，然后检查 CLAUDE.md
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SatinBloom {
public partial class BloomGame {
    readonly LuinMotion luin=new LuinMotion();
    Material luinMaterial,gardenMaterial;
    int galleryPose=-1;
    float guideHint=-10;
    int missed=-1;
    int GuideStep=>Mathf.Clamp((10-save.lesson.left)/2,0,5);
    float DeskTop=>layout.LessonTop;
    float GuideTray=>layout.Bottom-51;
    Rect GuideRack=>Box(195,GuideTray,213,58);
    bool FirstVisit=>!save.intro&&save.cleared==0&&journey.main==null;
    readonly Rect[] samples=new Rect[10];
    readonly (RawImage stone,RawImage face)[] guidePieces=new (RawImage,RawImage)[10];
    bool GuideReady(int i)=>GuideStep<5&&save.lesson.CanTake(i)&&save.lesson.t[i].f==LuinMotion.Order[GuideStep];
    void EnterGarden(){
        if(FirstVisit)BeginGuide();
        else OpenMap();
    }
    static readonly string[] HelloZh={"太好了！\n你又来看我了~","我还在想，\n你怎么还没来呀？","嘿，来得正好！\n陪我玩一局吧。","这次换你带我，\n好不好呀？","刚想到你，\n你就出现了！"};
    static readonly string[] HelloEn={"You came back!\nI missed you.","There you are!\nI was waiting.","Perfect timing!\nOne more game?","Your turn to\nshow me how!","I was just thinking\nabout you!"};
    string WelcomeLine(){
        int i=(Mathf.Max(1,save.luinVisits)-1)%HelloZh.Length;
        return L(HelloZh[i],HelloEn[i]);
    }
    void RevisitLuin(){
        if(moving)return;
        save.luinVisits=save.luinVisits==int.MaxValue?1:save.luinVisits+1;
        BeginGuide();
    }
    void BeginGuide(bool resume=false){
        sheet="";galleryPose=missed=-1;guideHint=-10;
        if(!resume||save.lesson?.t?.Length!=10)save.lesson=Round.Tutorial();
        save.lesson.Link();
        luin.Begin(save.motion&&GuideStep==0&&save.lesson.tray.Count==0);
        Go("Guide");
    }
    void LeaveGuide(bool finished){
        if(moving)return;
        bool start=finished&&FirstVisit;
        save.intro=true;save.lesson=null;galleryPose=-1;
        if(start)StartCampaign(0);
        else OpenMap();
    }
    void ShowLuin(int pose){
        if(moving)return;
        galleryPose=pose;luin.RestCamera();dirty=true;
    }
    void LuinScene(int pose,bool whole,bool finish){
        var viewport=layout.screen;
        float stage=DeskTop-layout.Top;
        var garden=Art("vale");
        float ratio=garden.width/(float)garden.height;
        float bh=Mathf.Max(whole?viewport.height:DeskTop-viewport.y+40,viewport.width/ratio)*1.09f;
        var bg=Pic("vale",Box(viewport.center.x,viewport.y+bh/2,bh*ratio,bh));
        Fill(viewport,whole?Fade(Classic?Deep:PearlInk,.38f):Fade(PearlAction,.19f));
        var halo=Plate("sprigs",Box(128,layout.Top+98,412,338));
        var art=Pic("guide",Box(195,422,400,600));
        root.GetComponentInParent<Canvas>().additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        rig=art.GetComponent<PortraitRig>()??art.gameObject.AddComponent<PortraitRig>();
        rig.GuidePose(pose);
        if(!luinMaterial){
            var shader=Resources.Load<Shader>("LuinStage");
            luinMaterial=new Material(shader);gardenMaterial=new Material(shader);
        }
        bg.material=gardenMaterial;
        art.material=luinMaterial;
        var rt=art.rectTransform;
        float room=layout.content.height-(finish?193:156);
        float wideH=whole?Mathf.Min(room,layout.content.width*1.70f):layout.LessonHeight;
        float wideX=whole?195+(pose==2?9:0):Mathf.Max(layout.LessonX+(pose==1?8:0),
            layout.Left+5+wideH*(pose==1?.286f:.238f));
        float wideY=whole?layout.Top+(finish?22:66)+Mathf.Max(0,room-wideH)*.4f+wideH*.5f:
                          layout.Top+stage*.5f;
        halo.rectTransform.anchoredPosition=new Vector2(whole?195:115,-layout.Top-121);
        halo.color=Fade(White,whole?.44f:.63f);
        anim.Add(t=>{
            bool live=save.motion;
            if(live)luin.Advance(Time.unscaledDeltaTime);
            float pull=whole||!live?1:luin.Pull;
            float pan=luin.Pan;
            float height=wideH*(1+.04f*(1-pull));
            float x=wideX+(1-pull)*3;
            float y=wideY+(1-pull)*(pan-.5f)*stage*.016f-(live?height*luin.lift:0);
            rt.localScale=Vector3.one*(height/600);
            rt.anchoredPosition=new Vector2(x,-y);
            gardenMaterial.SetFloat("_Blur",whole?1.1f:Mathf.Lerp(1.48f,1.32f,pull));
            bg.rectTransform.localScale=Vector3.one*(1+.035f*(1-pull));
            bg.rectTransform.anchoredPosition=new Vector2(viewport.center.x,
                -viewport.y-bh*.5f+(1-pull)*(pan*9-4));
            float wing=live?luin.wing:0;
            luinMaterial.SetVector("_Frame",new Vector4(height*2/3*scale,height*scale,wing*.018f,wing*.014f));
            luinMaterial.SetVector("_Lag",live?new Vector4(luin.left,luin.right,0,0):Vector4.zero);
        });
    }
    void LuinSpeech(string line,bool finish){
        int i0=usedImages,t0=usedText;
        float y=finish?layout.Bottom-115:layout.Top+Mathf.Max(127,(DeskTop-layout.Top)*.297f);
        float x=finish?195:layout.Right-91;
        float w=finish?290:164,h=finish?66:102;
        var bubble=Box(x,y,w,h);
        SoftControl(bubble,22,Fade(PearlFace,.96f));
        var tab=Box(bubble.x+48,bubble.y+1,78,28);
        Fill(Grow(tab,1.5f),PearlFace,15);Fill(tab,PearlAccent,14);
        Txt("Luin",tab,15,PrimaryInk);
        var dialogue=Txt(line,Box(x,y+6,w-16,h-18),16,PearlInk,false);
        if(save.chinese){
            dialogue.resizeTextForBestFit=false;
            dialogue.horizontalOverflow=HorizontalWrapMode.Overflow;
        }
        if(!finish&&save.motion&&luin.Pull<1&&GuideStep==0&&save.lesson.tray.Count==0){
            void FadeIn(Graphic g){
                Color c=g.color;
                anim.Add(t=>g.color=Fade(c,c.a*Mathf.SmoothStep(0,1,(luin.time-.26f)/.55f)));
            }
            for(int i=i0;i<usedImages;i++)FadeIn(images[i]);
            for(int i=t0;i<usedText;i++)FadeIn(labels[i]);
        }
    }
    void DrawGuide(){
        var g=save.lesson;
        int step=GuideStep;
        bool gallery=galleryPose>=0,finish=step==5;
        int pose=gallery?galleryPose:LuinMotion.Poses[step];
        LuinScene(pose,gallery||finish,finish);
        if(gallery){
            Btn("×",layout.Right-35,layout.Top+36,46,()=>ShowLuin(-1));
            SoftControl(Box(195,layout.Top+37,99,36),18,PearlGlass);
            Label("Luin",layout.Top+37,21,PearlInk);
            for(int k=0;k<3;k++){
                int j=k;
                Btn(new[]{L("招手","Wave"),L("眨眼","Wink"),L("飞吻","Kiss")}[k],
                    77+118*k,layout.buttons,107,()=>ShowLuin(j),k==galleryPose);
            }
            return;
        }
        bool welcome=!FirstVisit&&save.luinVisits>0&&step==0&&g.tray.Count==0;
        LuinSpeech(welcome?WelcomeLine():LuinMotion.Line(step,g.tray.Count!=0,save.chinese),finish);
        if(finish){
            Btn(FirstVisit?L("进入花园","Enter the garden"):L("返回地图","Back to map"),
                195,layout.Bottom-42,224,()=>LeaveGuide(true),true,49);
            return;
        }
        Zone(new Rect(layout.Left,layout.Top+40,layout.Right-177-layout.Left,DeskTop-layout.Top-40),()=>ShowLuin(pose),"luin");
        Btn(L("跳过","Skip"),layout.Right-48,layout.Top+31,75,()=>LeaveGuide(false),false,34);
        float lensX=layout.Right-45,lensY=DeskTop-43;
        PearlButton(5,lensX,lensY,46,()=>ShowLuin(pose));
        DrawGuideBoard(g,step);
    }
    void DrawGuideBoard(Round g,int step){
        float top=DeskTop;
        var full=layout.screen;
        var board=new Rect(full.x,top,full.width,full.yMax-top+35);
        Fill(board,Fade(PearlFace,.8f),28);
        board.y+=1.5f;
        if(Classic)Enamel(board,28,PearlFace,Finish.Panel);
        else Pic("pearlSheet"+Theme,board,White,28);
        float offset=layout.Compact;
        float line=top+29;
        float w=34-2*offset;
        int target=LuinMotion.Order[step];
        foreach(float x in new[]{146f,205f})GuideTile(target,Box(x,line,w,w*1.07f));
        Txt("+",Box(176,line,24,28),18,PearlInk);
        Pearl(32,Box(241,line,25,25));
        float dotY=line;
        for(int i=0;i<5;i++){
            Fill(Box(39+i*12,dotY,6,6),i<step?PearlAccent:Classic?Col(0x8cacb5):Color.Lerp(PearlInk,PearlAction,.76f),3);
            if(i==step)Shimmer(Fill(Box(39+i*12,dotY,8,8),PearlAccent,4));
        }
        float start=top+61;
        float pitch=layout.LessonPitch;
        float sep=pitch*1.064f;
        int cue=-1;
        for(int i=0;i<g.t.Length;i++){
            var piece=g.t[i];if(piece.gone)continue;
            int id=i;
            var r=samples[i]=Box(195+(piece.x-1.5f-piece.z*.095f)*pitch,
                start+(piece.y+.5f-piece.z*.11f)*sep,pitch*.95f,pitch*1.002f);
            if(cue<0&&GuideReady(i))cue=i;
            int first=usedImages;
            guidePieces[i]=GuideTile(piece.f,r,true);
            int end=usedImages;
            if(save.motion){
                var pos=new Vector2[end-first];
                for(int k=first;k<end;k++)pos[k-first]=images[k].rectTransform.anchoredPosition;
                anim.Add(t=>{
                    float age=t-guideHint;
                    float shake=id==missed&&age<.31f?Mathf.Sin(age*52)*3.4f*(1-age/.31f):0;
                    bool down=held&&!moving&&Grow(r,1.5f).Contains(origin);
                    for(int k=first;k<end;k++){
                        var rt=images[k].rectTransform;
                        rt.anchoredPosition=pos[k-first]+new Vector2(shake,0);
                        rt.localScale=Vector3.one*(down?TileMotion.Press(t-pulseAt):1);
                    }
                });
            }
            Zone(Grow(r,1.5f),()=>GuideTake(id),"lesson"+id);
        }
        if(cue>=0)PointAtTile(samples[cue],true);
        SoftControl(Grow(GuideRack,6),20,PearlGlass);
        for(int k=0;k<4;k++){
            if(k<g.tray.Count){
                GuideTile(g.t[g.tray[k]].f,GuideSlot(k));
                Zone(Grow(GuideSlot(k),3),GuidePrompt);
            }
            else if(Classic)EmptyWell(GuideSlot(k));
            else Fill(GuideSlot(k),PearlTone,9);
        }
        float row=GuideTray;
        PearlButton(8,40,row,49,()=>{if(!moving)BeginGuide();});
        PearlButton(7,layout.Right-39,line,43,GuidePrompt);
        PearlButton(24,350,row,49,()=>{save.sound=!save.sound;dirty=true;Commit();},save.sound);
    }
    void GuidePrompt(){missed=-1;guideHint=Time.unscaledTime;Tone(733,.12f,.04f);}
    Rect GuideSlot(int k)=>Box(195+(k-1.5f)*53,GuideTray,48,55);
    (RawImage stone,RawImage face) GuideTile(int face,Rect r,bool onBoard=false){
        var stone=onBoard?BoardStone(r):Ivory(Box(r.center.x,r.center.y,r.width*1.116f,r.height*1.145f));
        var mark=Pic("tile"+face,Fit(Grow(r,-r.width*.07f),1));
        return (stone,mark);
    }
    void GuideDrag(Vector2 from,Vector2 to){
        int HitGuide(Vector2 p){
            for(int i=samples.Length-1;i>=0;i--)
                if(!save.lesson.t[i].gone&&Grow(samples[i],1.5f).Contains(p))return i;
            return -1;
        }
        int id=HitGuide(from);
        if(id<0)return;
        int end=HitGuide(to);
        if(id==end||GuideRack.Contains(to))GuideTake(id);
        else if(end>=0&&GuideReady(id)&&GuideReady(end))StartCoroutine(GuideSwipe(id,end));
    }
    IEnumerator GuideSwipe(int first,int second){
        yield return GuideFly(first,true);
        yield return null;
        if(route=="Guide"&&GuideReady(second))yield return GuideFly(second);
        else moving=false;
    }
    void GuideTake(int id){
        if(moving||galleryPose>=0||GuideStep==5)return;
        if(!GuideReady(id)){
            missed=id;guideHint=Time.unscaledTime;Tone(195,.1f,.04f);
            return;
        }
        StartCoroutine(GuideFly(id));
    }
    IEnumerator GuideFly(int id,bool continueSwipe=false){
        moving=true;
        var g=save.lesson;int tile=g.t[id].f;
        var from=samples[id];int slot=g.tray.Count;
        int move=g.Pick(id);
        if(move< -1){moving=false;yield break;}
        bool pair=move>=0;
        var to=GuideSlot(slot);
        guidePieces[id].stone.color=guidePieces[id].face.color=Color.clear;
        if(!pair)luin.Cue(false);
        Commit();
        int rev=layoutRevision;
        yield return FlyArtwork(tile,from,to);
        if(pair){
            Tone(575+GuideStep*75,.18f,.035f);
            if(rev==layoutRevision&&save.motion){
                var incoming=GuideTile(tile,to);
                yield return Ease(.11f,t=>{
                    var d=new Vector2(-28*t,0);
                    incoming.stone.rectTransform.anchoredPosition=new Vector2(to.center.x,-to.center.y)+d;
                    incoming.face.rectTransform.anchoredPosition=new Vector2(to.center.x,-to.center.y)+d;
                });
            }
            luin.Cue(true);
        }else Tone(460,.10f,.026f);
        moving=continueSwipe;dirty=true;CancelTouch();
        if(pair&&save.motion&&rev==layoutRevision){
            yield return null;
            if(route=="Guide"&&rev==layoutRevision)
                StartCoroutine(SparkPair((to.center+GuideSlot(0).center)*.5f,tile,true));
        }
    }
}
}
