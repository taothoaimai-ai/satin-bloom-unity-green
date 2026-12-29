// Per-level art ownership is derived from first clears. Replaying a round
// never mints another print or turns a repeat win into a character debut.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace SatinBloom {
[Serializable] public class PrintDrop {
    public int level,who;
    public string id;
    public string[] bonus;
}
[Serializable] public class PrintBook {
    public bool full;
    public PrintDrop[] levels;
    // Keep earned slots and authored costumes fixed. Reorder the remaining
    // photo slots within each actual owner's collection, including bonus cards.
    public void RankUnopened(Portrait[] art,int first){
        var photos=art.Where(p=>p.who!=9).ToDictionary(p=>p.id);
        var upcoming=levels.Where(r=>r.level>=first).ToArray();
        var queues=upcoming.SelectMany(r=>new[]{r.id}.Concat(r.bonus))
            .Where(photos.ContainsKey).Select(id=>photos[id]).GroupBy(p=>p.who)
            .ToDictionary(g=>g.Key,g=>new Queue<string>(g.OrderBy(p=>p.rank).Select(p=>p.id)));
        string NextId(string id)=>photos.TryGetValue(id,out var p)?queues[p.who].Dequeue():id;
        foreach(var row in upcoming){
            row.id=NextId(row.id);
            for(int i=0;i<row.bonus.Length;i++)row.bonus[i]=NextId(row.bonus[i]);
        }
    }
    public Dictionary<string,int> Ownership(){
        var table=new Dictionary<string,int>();
        foreach(var drop in levels){
            if(!table.ContainsKey(drop.id))table[drop.id]=drop.level;
            foreach(var id in drop.bonus)table.Add(id,drop.level);
        }
        return table;
    }
}
[Serializable] public class PearlGrid {public int[] cells;}
[Serializable] public class PearlAtlas {public PearlGrid[] grids;}
public partial class BloomGame {
    PrintBook printBook;
    Dictionary<string,int> unlockedAfter;
    PearlGrid[] pearlGrids;
    int printIndex;
    void ReadPrints(){
        printBook=JsonUtility.FromJson<PrintBook>(Resources.Load<TextAsset>("AlbumRewards").text);
        if(!save.orderedAlbum){save.legacyPrintCount=save.cleared;save.orderedAlbum=true;}
        IndexPrints();
        printBook.RankUnopened(portraits,save.legacyPrintCount);
        unlockedAfter=printBook.Ownership();
        pearlGrids=JsonUtility.FromJson<PearlAtlas>(Resources.Load<TextAsset>("Pearls").text).grids;
    }
    bool OwnPrint(int i,string id){
        if(string.IsNullOrEmpty(id))return false;
        if(unlockedAfter.TryGetValue(id,out int level))return save.cleared>level;
        return data.people[i].styles.Any(s=>data.Art(i,s)==id&&save.Available(i,s));
    }
    // The first 12 cells are the original night/day paintings. The next
    // 18 are individually illustrated locations in two more sheets.
    static readonly int[] Gardens={6,7,2,0,3,12,13,14,15,16,17,18,19,20,1,21,22,9,4,23,24,25,26,5,27,28,29};
    // Use separate character papers as the backdrop, overlaid with the
    // matching painted scenery. Only the visible paper lives in memory.
    Material gardenDepth;
    string SceneCell(int who,bool day,out Rect cell){
        int index=Gardens[who];
        if(day){if(who==2)index=8;if(who==18)index=10;if(who==23)index=11;}
        if(route=="Table"&&sheet=="win"&&who==0)index=0;
        int rows=index<12?2:3;
        string key=index<6?"nightGarden":index<12?"dayGarden":index<21?"eastGarden":"westGarden";
        cell=Grow(Cell(index<12?index%6:(index-12)%9,3,rows),-.004f);
        return key;
    }
    void Garden(int who,bool day=false,float shade=.17f){
        var area=layout.screen;
        string key=SceneCell(who,day,out var cell);
        var tex=Art(key);
        float aspect=tex.width*cell.width/(tex.height*cell.height);
        float height=Mathf.Max(area.height,area.width/aspect);
        var skyLayer=Pic(key,Box(area.center.x,area.center.y,height*aspect,height),uv:cell);
        bool onBoard=route=="Table"&&sheet!="win";
        if(onBoard){
            if(!peeking){
                if(!gardenDepth)gardenDepth=new Material(Resources.Load<Shader>("LuinStage"));
                gardenDepth.SetFloat("_Depth",(layout.board.yMin-area.y)/area.height);
                float visible=cell.height*area.height/height;
                gardenDepth.SetVector("_VisibleUV",new Vector4(cell.center.y+visible*.5f,visible,layout.Unit*scale,0));
                gardenDepth.SetFloat("_Blur",0);
                skyLayer.material=gardenDepth;
            }
            return;
        }
        var paper=Art("paper"+who);float ratio=paper.width/(float)paper.height;
        height=Mathf.Max(area.height,area.width/ratio);
        var paperLayer=Pic("paper"+who,Box(area.center.x,area.center.y,height*ratio,height),Fade(White,.32f));
        if(!peeking){
            if(!gardenDepth)gardenDepth=new Material(Resources.Load<Shader>("LuinStage"));
            gardenDepth.SetFloat("_Depth",0);gardenDepth.SetFloat("_Blur",2.05f);
            skyLayer.material=paperLayer.material=gardenDepth;
        }
        Fill(area,Fade(Deep,shade));
    }
    void PrintFigure(string id,int who,Rect bounds,bool locked){
        var p=portraits.FirstOrDefault(t=>t.id==id);
        if(p==null){
            var person=data.people[who];
            int style=person.styles.First(s=>data.Art(who,s)==id);
            var raw=Art(id);
            var figure=Pic(id,Fit(bounds,raw.width/(float)raw.height));
            AnimateOriginal(figure,who,style,false,locked);
            if(save.motion)anim.Add(t=>gaze=Vector2.Lerp(gaze,t-lastContact<1.8f?pointerAim:
                new Vector2(.58f*Mathf.Sin(t*.91f),.5f*Mathf.Cos(t*.87f)),.13f));
        }else{
            var r=Fit(bounds,p.width/(float)p.height);
            var image=Pic(Preview(id),r,locked?Deep:White);
            if(!locked){Load(p);if(fullRes&&fullRes.name==id)image.texture=fullRes;}
            AnimateOriginal(image,who,0,false,locked,p);
        }
    }
    Material sealArt,sweepArt,reverseArt;
    SlotGame lastWin;
    string turnedId;
    float turnStart;
    void InitCardArt(){
        if(sealArt)return;
        sealArt=new Material(Resources.Load<Shader>("CardDetails"));
        sweepArt=new Material(sealArt);sweepArt.SetFloat("_Style",1);
        reverseArt=new Material(sealArt);reverseArt.SetFloat("_Style",2);
    }
    // Variants share the reward data, fixed safe-area anchor and bilingual text.
    int rewardFrame;
    void RewardSeal(bool debut){
        float u=layout.Unit;
        int kind=rewardFrame;
        float width=kind==0?88:kind==1?86:kind==2?81:78;
        float x=layout.Right-(14+width/2)*u,y=layout.Top;
        var tone=Classic?(debut?Col(0x954352):PearlFace):debut?Color.Lerp(PearlAccent,Col(0xbc6287),.78f):PearlAccent;
        string title=debut?L("初次相遇","First Meeting"):L("新卡片","New Card");
        float titleY,gemY;
        Color ink=White;
        if(kind==0){
            // Bring back the pointed folded ribbon from the first wardrobe.
            var tab=Box(x,y+46*u,width*u,92*u);
            var ribbon=Pic(null,tab,debut?Col(0x8b384f):Col(0x275b73));
            ribbon.material=GoldRelief(16);
            titleY=26;gemY=53;
        }else if(kind==1){
            // Floating enamel plaque.
            var tag=Box(x,y+44*u,width*u,62*u);
            SoftControl(tag,23*u,PearlFace);
            Fill(Grow(tag,-2*u),Color.Lerp(tone,PearlFace,.78f),21*u);
            Fill(Grow(tag,-3.3f*u),PearlFace,20*u);
            ink=PearlInk;titleY=33;gemY=56;
        }else if(kind==2){
            // Two offset, nested pills. The lower one holds the payout.
            var head=Box(x,y+31*u,width*u,34*u);
            var pay=Box(x,y+58*u,60*u,31*u);
            SoftControl(head,17*u,tone);
            SoftControl(pay,15.5f*u,PearlFace);
            titleY=30;gemY=58;
        }else{
            // A fluted brooch with pearl and gold edging.
            var seal=Box(x,y+47*u,width*u,width*u);
            Shadow(seal,width*.5f*u,10*u,4*u,Fade(Deep,.18f));
            Pic(null,seal,tone).material=sealArt;
            titleY=37;gemY=58;
        }
        float tw=width-(kind==1?10:kind==3?17:7);
        Txt(title,Box(x,y+titleY*u,tw*u,22*u),14*u,ink);
        float jewel=kind==0?24:21;
        Pearl(13,Box(x-(kind==0?15:12)*u,y+gemY*u,jewel*u,jewel*u));
        Txt(play.doubled?"+6":"+3",Box(x+(kind==0?14:12)*u,y+gemY*u,30*u,24*u),(kind==0?17:16)*u,kind==2?PearlInk:ink);
    }
    void CardTurn(Rect rect,int first,string id,bool arch=false){
        if(!save.motion||!play.firstClear)return;
        if(lastWin!=play||id!=turnedId){
            lastWin=play;turnedId=id;turnStart=Time.unscaledTime;
        }
        if(Time.unscaledTime-turnStart>1.02f)return;
        int end=usedImages;
        var outline=new Vector4(rect.width/rect.height,21/rect.height,arch?1:0,0);
        sweepArt.SetVector("_Outline",outline);reverseArt.SetVector("_Outline",outline);
        var back=Pic(null,rect,Classic?PearlFace:PearlAccent);back.material=reverseArt;
        var emblem=Pearl(15,Box(195,rect.center.y,rect.width*.44f,rect.width*.44f));
        var shine=Pic(null,rect);shine.material=sweepArt;
        var layers=images.Skip(first).Take(end-first).ToArray();
        float started=turnStart;
        anim.Add(t=>{
            float dt=t-started;
            float phase=Mathf.SmoothStep(0,1,dt/.61f);
            bool faceUp=phase>=.5f;
            // Rotate both faces around the same vertical axis. Art, frame
            // and glint share a pivot, so the cloth mesh keeps animating.
            float angle=180*(faceUp?phase-1:phase);
            var spin=Quaternion.Euler(0,angle,0);
            float lift=Mathf.Sin(Mathf.PI*Mathf.Clamp01(dt/.67f));
            float k=1-.16f*(1-phase)+.06f*lift;
            foreach(var layer in layers){
                layer.rectTransform.localRotation=spin;
                layer.rectTransform.localScale=faceUp?Vector3.one*k:Vector3.zero;
            }
            back.rectTransform.localRotation=emblem.rectTransform.localRotation=spin;
            back.rectTransform.localScale=emblem.rectTransform.localScale=faceUp?Vector3.zero:Vector3.one*k;
            shine.rectTransform.localRotation=spin;
            shine.rectTransform.localScale=Vector3.one*k;
            shine.color=Fade(White,faceUp?1-Mathf.SmoothStep(0,1,(dt-.78f)/.22f):0);
            sweepArt.SetFloat("_Sweep",Mathf.Lerp(-.26f,1.82f,Mathf.Clamp01((dt-.33f)/.64f)));
        });
    }
    float PrintButtonY=>Mathf.Min(725-layout.RewardLift,layout.Bottom-48);
    void DrawPortraitCard(bool reward){
        taps.Clear();
        int level=reward?play.level:focusLevel;
        var cfg=data.levels[level];var drop=printBook.levels[level];
        bool debut=reward&&play.firstClear&&data.people[cfg.fairy].unlock==level;
        bool moon=reward&&!debut;
        int count=reward?1+drop.bonus.Length:1;
        printIndex=reward?Mathf.Clamp(printIndex,0,count-1):0;
        string id=reward?(printIndex==0?drop.id:drop.bonus[printIndex-1]):
            data.Art(cfg.fairy,cfg.style<0?save.wearing[cfg.fairy]:cfg.style);
        int who=portraits.FirstOrDefault(p=>p.id==id)?.who??cfg.fairy;
        var person=data.people[who];
        float top=layout.Top,bottom=layout.Bottom;
        float action=PrintButtonY;
        float gift=action-55,u=layout.Unit;
        bool offer=reward&&play.firstClear&&CanOffer(VideoPlacement.ExtraShards);
        float available=action-(offer?90:42)*u;
        float stageTop=top+(reward?82*u:70),stageBottom=reward?available-(moon?55*u:0):gift-28;
        float height=stageBottom-stageTop;
        var rect=Box(195,(stageTop+stageBottom)*.5f,Mathf.Min(layout.content.width-56,height*.69f),height);
        if(reward)InitCardArt();
        if(moon){
            Pic("pearlWash"+Theme,layout.screen);
            int first=usedImages;
            Pic(null,Grow(new Rect(rect.x,rect.y+6,rect.width,rect.height),7),Col(0x2a3a54,.09f),21,true);
            Pic(null,Grow(rect,7),Col(0x8fabc4,.23f),21,true);
            Pic(null,Grow(rect,5),Classic?Gold:White,20,true);
            Pic("paper"+who,rect,White,18,true);
            Pic("arch",Grow(rect,6),Fade(White,.75f));
            PrintFigure(id,who,Grow(rect,-9),false);
            CardTurn(Grow(rect,7),first,id,true);
            Label(person.name,stageBottom+30*u,29*u,PearlInk);
        }else{
            Garden(who);
            Pic("dusk",layout.screen);
            Sparkles(16);
            if(debut){
                Txt(person.name,Box(195-21*u,top+43*u,197*u,60*u),34*u,White);
            }else Label(person.name,top+36,29);
            int first=usedImages;
            PrintFigure(id,who,Box(195,rect.center.y,layout.content.width-28,rect.height),!reward&&level>=save.cleared);
            if(reward)CardTurn(rect,first,id);
        }
        if(!reward){
            PearlButton(31,layout.Right-36,top+36,46,()=>Overlay(""));
            Label(L("第 "+Number(level)+" 关","Level "+Number(level)),gift-2,16);
            Btn(ResumeAt(level)!=null?L("继续","Resume"):L("开始","Play"),195,action,176,()=>StartCampaign(level),true,51);
            return;
        }
        Zone(rect,()=>OpenPicture(who,id),"reward-portrait");
        if(count>1){
            Btn("‹",layout.Left+33,rect.center.y,46,()=>{printIndex=(printIndex+count-1)%count;dirty=true;});
            Btn("›",layout.Right-33,rect.center.y,46,()=>{printIndex=(printIndex+1)%count;dirty=true;});
            Txt((printIndex+1)+" / "+count,Box(layout.Left+52,top+34,78,23),14,moon?PearlInk:Cream);
        }
        if(play.firstClear)RewardSeal(debut&&printIndex==0);
        else Label(new string('★',Math.Max(1,save.stars[level])),top+40*u,18,PearlAccent);
        if(offer){
            int first=usedImages,label=usedText;
            float y=action-57*u;
            var b=Box(195,y,132*u,43*u);
            SoftControl(b,20*u,PearlFace);
            Pearl(13,Box(195-19*u,y,26*u,26*u));
            Txt("+3",Box(195+17*u,y,43*u,29*u),18*u,PearlInk);
            var flag=Box(b.xMax-4*u,b.y+4*u,22*u,22*u);
            PlaySeal(flag,true);
            CueButton(first,label,VideoPlacement.ExtraShards);
            Action watch=()=>Watch(VideoPlacement.ExtraShards);
            Zone(Grow(b,3*u),watch,"extra-shards");
            Zone(Grow(flag,4*u),watch,"extra-shards-badge");
        }
        Btn(L("地图","Map"),195-75*u,action,138*u,OpenMap,false,50*u,true);
        Btn(level==287?L("返回地图","Return"):L("下一关","Next Level"),195+75*u,action,138*u,NextPuzzle,true,50*u,true);
        if(play.dailyBonus&&action+53*u<bottom){
            Txt(L("每日首胜","Daily Win"),Box(195-28*u,action+45*u,96*u,26*u),13*u,moon?PearlInk:Cream);
            Pearl(13,Box(195+27*u,action+45*u,19*u,19*u));
            Txt("+3",Box(195+53*u,action+45*u,33*u,24*u),14*u,moon?PearlInk:Cream);
        }
    }
}
}
